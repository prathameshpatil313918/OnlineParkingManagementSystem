using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineParkingManagementSystem.Data;
using OnlineParkingManagementSystem.Models;
using OnlineParkingManagementSystem.Services;
using OnlineParkingManagementSystem.ViewModels;

namespace OnlineParkingManagementSystem.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IRazorpayPaymentService _razorpayService;

        public PaymentController(ApplicationDbContext context, IRazorpayPaymentService razorpayService)
        {
            _context = context;
            _razorpayService = razorpayService;
        }

        // GET: /Payment/Pay?bookingId=5
        [HttpGet]
        public async Task<IActionResult> Pay(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.ParkingSlot)
                .Include(b => b.User)
                .Include(b => b.Payment)
                .Include(b => b.Ticket)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking reservation not found.";
                return RedirectToAction("Index", "Parking");
            }

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && booking.UserId.ToString() != userIdStr)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (booking.PaymentStatus == "Success" && booking.Ticket != null)
            {
                TempData["SuccessMessage"] = "This booking has already been paid and confirmed.";
                return RedirectToAction("ViewTicket", "Ticket", new { id = booking.Ticket.TicketId });
            }

            // 1. Verify Razorpay API key configuration
            bool isConfigured = _razorpayService.IsConfigured();
            string? configError = null;
            string razorpayOrderId = string.Empty;

            if (!isConfigured)
            {
                configError = "Razorpay Test Mode API keys are not configured. Please specify a valid KeyId (e.g. rzp_test_...) and KeySecret in appsettings.json.";
            }
            else
            {
                // Create Razorpay order strictly via Razorpay API using server-side booking.TotalAmount
                var orderResult = _razorpayService.CreateOrder(booking.BookingId, booking.TotalAmount);

                if (!orderResult.Success)
                {
                    configError = orderResult.ErrorMessage ?? "Unable to create order with Razorpay API. Please verify your API keys and internet connection.";
                }
                else
                {
                    razorpayOrderId = orderResult.OrderId;

                    // Record or update initial pending payment with official Razorpay Order ID
                    var payment = booking.Payment;
                    if (payment == null)
                    {
                        payment = new Payment
                        {
                            BookingId = booking.BookingId,
                            RazorpayOrderId = orderResult.OrderId,
                            Amount = booking.TotalAmount,
                            Currency = orderResult.Currency,
                            PaymentStatus = "Pending",
                            PaymentDate = DateTime.Now
                        };
                        _context.Payments.Add(payment);
                    }
                    else
                    {
                        payment.RazorpayOrderId = orderResult.OrderId;
                        payment.Amount = booking.TotalAmount;
                        payment.Currency = orderResult.Currency;
                        payment.PaymentStatus = "Pending";
                        payment.PaymentDate = DateTime.Now;
                    }

                    await _context.SaveChangesAsync();
                }
            }

            var viewModel = new PaymentCheckoutViewModel
            {
                BookingId = booking.BookingId,
                SlotNumber = booking.ParkingSlot?.SlotNumber ?? "Unknown",
                VehicleNumber = booking.VehicleNumber,
                VehicleType = booking.VehicleType,
                BookingDate = booking.BookingDate,
                EntryTime = booking.EntryTime,
                ExitTime = booking.ExitTime,
                DurationHours = booking.DurationHours,
                Amount = booking.TotalAmount,
                RazorpayKeyId = _razorpayService.GetPublicKey(),
                RazorpayOrderId = razorpayOrderId,
                Currency = "INR",
                CustomerName = booking.User?.Name ?? User.Identity?.Name ?? "Customer",
                CustomerEmail = booking.User?.Email ?? "customer@example.com",
                CustomerMobile = booking.User?.MobileNumber ?? "9999999999",
                IsConfigured = isConfigured && string.IsNullOrEmpty(configError),
                ConfigurationErrorMessage = configError
            };

            return View(viewModel);
        }

        // POST: /Payment/VerifyPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyPayment(string rzp_orderid, string rzp_paymentid, string rzp_signature, int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.ParkingSlot)
                .Include(b => b.Payment)
                .Include(b => b.Ticket)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking reservation not found.";
                return RedirectToAction("Index", "Parking");
            }

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && booking.UserId.ToString() != userIdStr)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            // 1. Guard against duplicate verification calls for already confirmed bookings
            if (booking.PaymentStatus == "Success" && booking.Ticket != null)
            {
                TempData["SuccessMessage"] = "Payment has already been confirmed for this booking.";
                return RedirectToAction("ViewTicket", "Ticket", new { id = booking.Ticket.TicketId });
            }

            // 2. Cryptographic HMAC-SHA256 Signature Verification on Server
            bool isSignatureValid = _razorpayService.VerifyPaymentSignature(rzp_orderid, rzp_paymentid, rzp_signature);

            if (!isSignatureValid)
            {
                booking.BookingStatus = "Failed";
                booking.PaymentStatus = "Failed";

                if (booking.Payment != null)
                {
                    booking.Payment.PaymentStatus = "Failed";
                    booking.Payment.RazorpayPaymentId = rzp_paymentid;
                    booking.Payment.RazorpaySignature = rzp_signature;
                }

                await _context.SaveChangesAsync();
                TempData["FailureReason"] = "Cryptographic signature verification failed. The payment response is invalid or tampered.";
                return RedirectToAction("PaymentFailed", new { bookingId });
            }

            // 3. Payment Status Verification via Razorpay API: Confirm Payment is CAPTURED
            var captureCheck = _razorpayService.VerifyPaymentCaptured(rzp_paymentid, rzp_orderid);

            if (!captureCheck.IsSuccess)
            {
                booking.BookingStatus = "Failed";
                booking.PaymentStatus = "Failed";

                if (booking.Payment != null)
                {
                    booking.Payment.PaymentStatus = "Failed";
                    booking.Payment.RazorpayPaymentId = rzp_paymentid;
                    booking.Payment.RazorpaySignature = rzp_signature;
                }

                await _context.SaveChangesAsync();
                TempData["FailureReason"] = captureCheck.ErrorMessage ?? $"Payment is not in captured status (current status: '{captureCheck.Status}').";
                return RedirectToAction("PaymentFailed", new { bookingId });
            }

            // 4. Payment verified and captured! Update booking, parking slot, and payment record
            booking.PaymentStatus = "Success";
            booking.BookingStatus = "Confirmed";

            // Mark slot status as Booked
            if (booking.ParkingSlot != null)
            {
                booking.ParkingSlot.Status = "Booked";
            }

            if (booking.Payment != null)
            {
                booking.Payment.RazorpayOrderId = rzp_orderid;
                booking.Payment.RazorpayPaymentId = rzp_paymentid;
                booking.Payment.RazorpaySignature = rzp_signature;
                booking.Payment.PaymentStatus = "Success";
                booking.Payment.PaymentDate = DateTime.Now;
            }

            // Generate Ticket if not already generated
            Ticket? ticket = booking.Ticket;
            if (ticket == null)
            {
                ticket = new Ticket
                {
                    BookingId = booking.BookingId,
                    TicketNumber = $"TKT-{DateTime.UtcNow:yyyyMMdd}-{booking.BookingId:D4}",
                    GeneratedAt = DateTime.Now,
                    IsVehicleEntered = false,
                    IsVehicleExited = false
                };
                _context.Tickets.Add(ticket);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Payment verified successfully! Your parking ticket has been issued.";
            return RedirectToAction("ViewTicket", "Ticket", new { id = ticket.TicketId });
        }

        // GET: /Payment/PaymentFailed
        [HttpGet]
        public IActionResult PaymentFailed(int bookingId)
        {
            ViewData["BookingId"] = bookingId;
            return View();
        }
    }
}
