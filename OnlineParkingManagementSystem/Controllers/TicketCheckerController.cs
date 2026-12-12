using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineParkingManagementSystem.Data;
using OnlineParkingManagementSystem.Models;
using OnlineParkingManagementSystem.ViewModels;

namespace OnlineParkingManagementSystem.Controllers
{
    [Authorize(Roles = "TicketChecker,Admin")]
    public class TicketCheckerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TicketCheckerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /TicketChecker
        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var today = DateTime.Today;

            var viewModel = new TicketCheckerDashboardViewModel
            {
                SearchTerm = search,
                TodayTotalBookings = await _context.Bookings.CountAsync(b => b.BookingDate == today),
                CurrentlyParkedCount = await _context.Tickets.CountAsync(t => t.IsVehicleEntered && !t.IsVehicleExited),
                ExitedTodayCount = await _context.Tickets.CountAsync(t => t.IsVehicleExited && t.VehicleExitedAt.HasValue && t.VehicleExitedAt.Value.Date == today),
                PendingArrivalsCount = await _context.Bookings.CountAsync(b => b.BookingDate == today && b.BookingStatus == "Confirmed" && (b.Ticket == null || !b.Ticket.IsVehicleEntered)),

                TodayTickets = await _context.Tickets
                    .Include(t => t.Booking!)
                        .ThenInclude(b => b.User)
                    .Include(t => t.Booking!)
                        .ThenInclude(b => b.ParkingSlot)
                    .Include(t => t.Booking!)
                        .ThenInclude(b => b.Payment)
                    .Where(t => t.Booking != null && t.Booking.BookingDate == today)
                    .OrderByDescending(t => t.TicketId)
                    .Take(15)
                    .ToListAsync()
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                viewModel.SearchResults = await _context.Tickets
                    .Include(t => t.Booking!)
                        .ThenInclude(b => b.User)
                    .Include(t => t.Booking!)
                        .ThenInclude(b => b.ParkingSlot)
                    .Include(t => t.Booking!)
                        .ThenInclude(b => b.Payment)
                    .Where(t => t.TicketNumber.Contains(term) ||
                                (t.Booking != null && (
                                    t.Booking.VehicleNumber.Contains(term) ||
                                    t.Booking.BookingId.ToString() == term ||
                                    (t.Booking.User != null && (t.Booking.User.Email.Contains(term) || t.Booking.User.MobileNumber.Contains(term) || t.Booking.User.Name.Contains(term)))
                                )))
                    .OrderByDescending(t => t.TicketId)
                    .ToListAsync();
            }

            return View(viewModel);
        }

        // POST: /TicketChecker/Search
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Search(string? searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return RedirectToAction(nameof(Index));
            }

            var term = searchTerm.Trim();

            // If exact match on ticket number, go straight to ticket details
            var exactTicket = await _context.Tickets.FirstOrDefaultAsync(t => t.TicketNumber.ToLower() == term.ToLower());
            if (exactTicket != null)
            {
                return RedirectToAction(nameof(Details), new { id = exactTicket.TicketId });
            }

            // Otherwise return to Index with search filter results
            return RedirectToAction(nameof(Index), new { search = term });
        }

        // GET: /TicketChecker/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.User)
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.ParkingSlot)
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.Payment)
                .FirstOrDefaultAsync(t => t.TicketId == id);

            if (ticket == null)
            {
                TempData["ErrorMessage"] = "Ticket not found with ID #" + id;
                return RedirectToAction(nameof(Index));
            }

            return View(ticket);
        }

        // POST: /TicketChecker/MarkEntry
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkEntry(int ticketId, string? returnUrl = null)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.ParkingSlot)
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.Payment)
                .FirstOrDefaultAsync(t => t.TicketId == ticketId);

            if (ticket == null || ticket.Booking == null)
            {
                TempData["ErrorMessage"] = "Ticket or booking record not found.";
                return RedirectToAction(nameof(Index));
            }

            if (ticket.IsVehicleEntered)
            {
                TempData["ErrorMessage"] = $"Vehicle has already entered at {ticket.VehicleEnteredAt:hh:mm tt}.";
                return RedirectToAction(nameof(Details), new { id = ticketId });
            }

            if (ticket.Booking.PaymentStatus != "Success")
            {
                TempData["ErrorMessage"] = "Cannot allow entry. Payment is not confirmed.";
                return RedirectToAction(nameof(Details), new { id = ticketId });
            }

            // 1. Mark vehicle entered
            ticket.IsVehicleEntered = true;
            ticket.VehicleEnteredAt = DateTime.Now;
            ticket.CheckedBy = User.Identity?.Name ?? "Security Staff";
            ticket.Booking.BookingStatus = "Confirmed";

            // 2. Toggle parking slot status to "Occupied"
            if (ticket.Booking.ParkingSlot != null)
            {
                ticket.Booking.ParkingSlot.Status = "Occupied";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"[ENTRY RECORDED] Vehicle {ticket.Booking.VehicleNumber} entered at {ticket.VehicleEnteredAt:hh:mm tt}. Slot {ticket.Booking.ParkingSlot?.SlotNumber} is now marked OCCUPIED.";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Details), new { id = ticketId });
        }

        // POST: /TicketChecker/MarkExit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkExit(int ticketId, string? returnUrl = null)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.ParkingSlot)
                .FirstOrDefaultAsync(t => t.TicketId == ticketId);

            if (ticket == null || ticket.Booking == null)
            {
                TempData["ErrorMessage"] = "Ticket or booking record not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!ticket.IsVehicleEntered)
            {
                TempData["ErrorMessage"] = "Vehicle has not yet entered the parking premises.";
                return RedirectToAction(nameof(Details), new { id = ticketId });
            }

            if (ticket.IsVehicleExited)
            {
                TempData["ErrorMessage"] = $"Vehicle has already exited at {ticket.VehicleExitedAt:hh:mm tt}.";
                return RedirectToAction(nameof(Details), new { id = ticketId });
            }

            // 1. Mark vehicle exited
            ticket.IsVehicleExited = true;
            ticket.VehicleExitedAt = DateTime.Now;
            ticket.Booking.BookingStatus = "Completed";

            // 2. Toggle parking slot status back to "Available"
            if (ticket.Booking.ParkingSlot != null)
            {
                ticket.Booking.ParkingSlot.Status = "Available";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"[EXIT RECORDED] Vehicle {ticket.Booking.VehicleNumber} exited at {ticket.VehicleExitedAt:hh:mm tt}. Slot {ticket.Booking.ParkingSlot?.SlotNumber} is now released and AVAILABLE.";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Details), new { id = ticketId });
        }
    }
}
