using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OnlineParkingManagementSystem.Data;
using OnlineParkingManagementSystem.Models;
using OnlineParkingManagementSystem.Services;
using OnlineParkingManagementSystem.ViewModels;

namespace OnlineParkingManagementSystem.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IParkingPricingService _pricingService;

        public BookingController(ApplicationDbContext context, IParkingPricingService pricingService)
        {
            _context = context;
            _pricingService = pricingService;
        }

        // GET: /Booking/Create?slotId=5
        [HttpGet]
        public async Task<IActionResult> Create(int? slotId)
        {
            var availableSlots = await _context.ParkingSlots
                .Where(s => s.Status == "Available")
                .OrderBy(s => s.SlotNumber)
                .ToListAsync();

            if (!availableSlots.Any())
            {
                TempData["ErrorMessage"] = "Currently, there are no available parking slots. Please check back later.";
                return RedirectToAction("Index", "Parking");
            }

            var model = new BookingCreateViewModel
            {
                BookingDate = DateTime.Today,
                EntryTime = DateTime.Now.ToString("HH:00"),
                ExitTime = DateTime.Now.AddHours(2).ToString("HH:00"),
                DurationHours = 2,
                AvailableSlotsList = availableSlots.Select(s => new SelectListItem
                {
                    Value = s.SlotId.ToString(),
                    Text = $"{s.SlotNumber} - {s.VehicleType} (₹{s.HourlyRate}/hr, {s.LocationFloor})"
                }).ToList()
            };

            ParkingSlot? selectedSlot = null;
            if (slotId.HasValue)
            {
                selectedSlot = availableSlots.FirstOrDefault(s => s.SlotId == slotId.Value);
            }

            if (selectedSlot == null)
            {
                selectedSlot = availableSlots.First();
            }

            model.SlotId = selectedSlot.SlotId;
            model.SlotNumber = selectedSlot.SlotNumber;
            model.HourlyRate = selectedSlot.HourlyRate;
            model.LocationFloor = selectedSlot.LocationFloor ?? "Ground Floor";
            model.VehicleType = selectedSlot.VehicleType;

            DateTime entryDt = model.BookingDate.Date.Add(DateTime.Now.TimeOfDay);
            DateTime exitDt = entryDt.AddHours(2);
            var pricing = _pricingService.CalculatePrice(selectedSlot.HourlyRate, entryDt, exitDt);

            model.DurationHours = pricing.DurationHours;
            model.TotalAmount = pricing.FinalAmount;

            return View(model);
        }

        // POST: /Booking/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookingCreateViewModel model)
        {
            var slot = await _context.ParkingSlots.FindAsync(model.SlotId);
            if (slot == null)
            {
                ModelState.AddModelError("SlotId", "Selected parking slot does not exist.");
            }

            // Boundary Date checks
            if (model.BookingDate.Date < DateTime.Today)
            {
                ModelState.AddModelError("BookingDate", "Booking date cannot be in the past.");
            }

            if (model.BookingDate.Date > DateTime.Today.AddDays(30))
            {
                ModelState.AddModelError("BookingDate", "Advance bookings are allowed up to 30 days only.");
            }

            // Parse entry and exit times
            if (!TimeSpan.TryParse(model.EntryTime, out var entrySpan))
            {
                ModelState.AddModelError("EntryTime", "Invalid entry time format.");
            }

            if (!TimeSpan.TryParse(model.ExitTime, out var exitSpan))
            {
                ModelState.AddModelError("ExitTime", "Invalid exit time format.");
            }

            DateTime entryDateTime = model.BookingDate.Date.Add(entrySpan);
            DateTime exitDateTime = model.BookingDate.Date.Add(exitSpan);

            // Handle overnight bookings if exit time is earlier than entry time
            if (exitSpan < entrySpan)
            {
                exitDateTime = exitDateTime.AddDays(1);
            }
            else if (exitSpan == entrySpan)
            {
                ModelState.AddModelError("ExitTime", "Exit time must be later than entry time.");
            }

            if (model.BookingDate.Date == DateTime.Today && entryDateTime < DateTime.Now.AddMinutes(-15))
            {
                ModelState.AddModelError("EntryTime", "Entry time cannot be in the past.");
            }

            // Overlap & double-booking prevention check
            if (ModelState.IsValid)
            {
                bool hasConflict = await _context.Bookings.AnyAsync(b =>
                    b.SlotId == model.SlotId &&
                    b.BookingStatus != "Cancelled" &&
                    b.BookingStatus != "Failed" &&
                    (b.EntryTime < exitDateTime && b.ExitTime > entryDateTime));

                if (hasConflict)
                {
                    ModelState.AddModelError(string.Empty,
                        $"Slot {slot?.SlotNumber} is already booked for the selected time window. Please choose another time or a different parking slot.");
                }
            }

            if (!ModelState.IsValid)
            {
                var availableSlots = await _context.ParkingSlots
                    .Where(s => s.Status == "Available")
                    .OrderBy(s => s.SlotNumber)
                    .ToListAsync();

                model.AvailableSlotsList = availableSlots.Select(s => new SelectListItem
                {
                    Value = s.SlotId.ToString(),
                    Text = $"{s.SlotNumber} - {s.VehicleType} (₹{s.HourlyRate}/hr, {s.LocationFloor})"
                }).ToList();

                if (slot != null)
                {
                    model.SlotNumber = slot.SlotNumber;
                    model.HourlyRate = slot.HourlyRate;
                    model.LocationFloor = slot.LocationFloor ?? "";
                }

                return View(model);
            }

            // Calculate exact pricing using the centralized pricing service (prevents client-side price tampering)
            var pricing = _pricingService.CalculatePrice(slot!.HourlyRate, entryDateTime, exitDateTime);

            if (pricing.DurationHours <= 0 || pricing.DurationHours > 72)
            {
                ModelState.AddModelError(string.Empty, "Booking duration must be between 1 and 72 hours.");
                return View(model);
            }

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var booking = new Booking
            {
                UserId = userId,
                SlotId = model.SlotId,
                VehicleNumber = model.VehicleNumber.Trim().ToUpper(),
                VehicleType = model.VehicleType,
                BookingDate = model.BookingDate.Date,
                EntryTime = entryDateTime,
                ExitTime = exitDateTime,
                DurationHours = pricing.DurationHours,
                TotalAmount = pricing.FinalAmount,
                BookingStatus = "Pending",
                PaymentStatus = "Pending",
                CreatedAt = DateTime.Now
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // Redirect to Razorpay Payment module
            return RedirectToAction("Pay", "Payment", new { bookingId = booking.BookingId });
        }

        // AJAX API: /Booking/CalculatePrice
        [HttpGet]
        public async Task<IActionResult> CalculatePrice(int slotId, string entryTime, string exitTime)
        {
            var slot = await _context.ParkingSlots.FindAsync(slotId);
            if (slot == null)
            {
                return Json(new { success = false, message = "Parking slot not found" });
            }

            if (!TimeSpan.TryParse(entryTime, out var entrySpan) || !TimeSpan.TryParse(exitTime, out var exitSpan))
            {
                return Json(new { success = false, message = "Invalid time format" });
            }

            var baseDate = DateTime.Today;
            var entryDt = baseDate.Add(entrySpan);
            var exitDt = baseDate.Add(exitSpan);
            if (exitSpan < entrySpan)
            {
                exitDt = exitDt.AddDays(1);
            }

            var result = _pricingService.CalculatePrice(slot.HourlyRate, entryDt, exitDt);

            return Json(new
            {
                success = true,
                durationHours = result.DurationHours,
                durationText = result.DurationText,
                hourlyRate = result.HourlyRate,
                subtotal = result.Subtotal,
                discount = result.DiscountAmount,
                finalAmount = result.FinalAmount,
                formattedRate = "₹" + result.HourlyRate.ToString("N2"),
                formattedSubtotal = "₹" + result.Subtotal.ToString("N2"),
                formattedDiscount = result.DiscountAmount > 0 ? "-₹" + result.DiscountAmount.ToString("N2") : "₹0.00",
                formattedFinal = "₹" + result.FinalAmount.ToString("N2")
            });
        }

        // GET: /Booking/MyBookings
        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var bookings = await _context.Bookings
                .Include(b => b.ParkingSlot)
                .Include(b => b.Payment)
                .Include(b => b.Ticket)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(bookings);
        }

        // POST: /Booking/CancelBooking/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var booking = await _context.Bookings
                .Include(b => b.ParkingSlot)
                .Include(b => b.Ticket)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking reservation not found.";
                return RedirectToAction(nameof(MyBookings));
            }

            // Authorization check: Only booking owner or Admin can cancel
            if (!User.IsInRole("Admin") && booking.UserId.ToString() != userIdStr)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            // Check if vehicle has already entered or completed
            if (booking.Ticket != null && booking.Ticket.IsVehicleEntered)
            {
                TempData["ErrorMessage"] = "Cannot cancel booking: Vehicle has already entered the parking facility.";
                return RedirectToAction(nameof(MyBookings));
            }

            if (booking.BookingStatus == "Completed" || booking.BookingStatus == "Cancelled")
            {
                TempData["ErrorMessage"] = $"Booking is already {booking.BookingStatus.ToLower()}.";
                return RedirectToAction(nameof(MyBookings));
            }

            booking.BookingStatus = "Cancelled";

            // If slot was occupied or booked, reset to Available
            if (booking.ParkingSlot != null && booking.ParkingSlot.Status == "Booked")
            {
                booking.ParkingSlot.Status = "Available";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Booking #{booking.BookingId} has been successfully cancelled.";
            return RedirectToAction(nameof(MyBookings));
        }
    }
}
