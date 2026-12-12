using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineParkingManagementSystem.Data;
using OnlineParkingManagementSystem.Models;
using OnlineParkingManagementSystem.ViewModels;

namespace OnlineParkingManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Dashboard
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var today = DateTime.Today;

            var viewModel = new AdminDashboardViewModel
            {
                TotalSlots = await _context.ParkingSlots.CountAsync(),
                AvailableSlots = await _context.ParkingSlots.CountAsync(s => s.Status == "Available"),
                OccupiedSlots = await _context.ParkingSlots.CountAsync(s => s.Status == "Occupied"),
                BookedSlots = await _context.ParkingSlots.CountAsync(s => s.Status == "Booked"),

                TotalBookings = await _context.Bookings.CountAsync(),
                TotalUsers = await _context.Users.CountAsync(),
                TotalPaymentsCount = await _context.Payments.CountAsync(p => p.PaymentStatus == "Success"),
                TotalRevenue = await _context.Payments.Where(p => p.PaymentStatus == "Success").SumAsync(p => (decimal?)p.Amount) ?? 0m,

                TodayBookingsCount = await _context.Bookings.CountAsync(b => b.BookingDate == today),
                TodayRevenue = await _context.Payments
                    .Where(p => p.PaymentStatus == "Success" && p.PaymentDate.Date == today)
                    .SumAsync(p => (decimal?)p.Amount) ?? 0m,

                RecentBookings = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.ParkingSlot)
                    .Include(b => b.Payment)
                    .Include(b => b.Ticket)
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(5)
                    .ToListAsync(),

                RecentPayments = await _context.Payments
                    .Include(p => p.Booking!)
                        .ThenInclude(b => b.User)
                    .OrderByDescending(p => p.PaymentDate)
                    .Take(5)
                    .ToListAsync(),

                RecentUsers = await _context.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(5)
                    .ToListAsync(),

                SlotsSummary = await _context.ParkingSlots
                    .OrderBy(s => s.SlotNumber)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // --- SLOT MANAGEMENT (CRUD) ---

        // GET: /Admin/Slots
        [HttpGet]
        public async Task<IActionResult> Slots()
        {
            var slots = await _context.ParkingSlots
                .Include(s => s.Bookings)
                .OrderBy(s => s.SlotNumber)
                .ToListAsync();

            return View(slots);
        }

        // GET: /Admin/CreateSlot
        [HttpGet]
        public IActionResult CreateSlot()
        {
            var slot = new ParkingSlot
            {
                VehicleType = "Car",
                HourlyRate = 50.00m,
                Status = "Available",
                LocationFloor = "Ground Floor"
            };
            return View(slot);
        }

        // POST: /Admin/CreateSlot
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSlot(ParkingSlot slot)
        {
            if (await _context.ParkingSlots.AnyAsync(s => s.SlotNumber.ToLower() == slot.SlotNumber.Trim().ToLower()))
            {
                ModelState.AddModelError("SlotNumber", $"Slot number '{slot.SlotNumber}' already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(slot);
            }

            slot.SlotNumber = slot.SlotNumber.Trim().ToUpper();
            _context.ParkingSlots.Add(slot);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Parking Slot {slot.SlotNumber} added successfully.";
            return RedirectToAction(nameof(Slots));
        }

        // GET: /Admin/EditSlot/5
        [HttpGet]
        public async Task<IActionResult> EditSlot(int id)
        {
            var slot = await _context.ParkingSlots.FindAsync(id);
            if (slot == null)
            {
                TempData["ErrorMessage"] = "Parking slot not found.";
                return RedirectToAction(nameof(Slots));
            }
            return View(slot);
        }

        // POST: /Admin/EditSlot/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditSlot(ParkingSlot slot)
        {
            if (await _context.ParkingSlots.AnyAsync(s => s.SlotId != slot.SlotId && s.SlotNumber.ToLower() == slot.SlotNumber.Trim().ToLower()))
            {
                ModelState.AddModelError("SlotNumber", $"Another slot with number '{slot.SlotNumber}' already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(slot);
            }

            var existing = await _context.ParkingSlots.FindAsync(slot.SlotId);
            if (existing == null)
            {
                return NotFound();
            }

            existing.SlotNumber = slot.SlotNumber.Trim().ToUpper();
            existing.VehicleType = slot.VehicleType;
            existing.HourlyRate = slot.HourlyRate;
            existing.Status = slot.Status;
            existing.LocationFloor = slot.LocationFloor;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Parking Slot {existing.SlotNumber} updated successfully.";
            return RedirectToAction(nameof(Slots));
        }

        // POST: /Admin/DeleteSlot/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSlot(int id)
        {
            var slot = await _context.ParkingSlots
                .Include(s => s.Bookings)
                .FirstOrDefaultAsync(s => s.SlotId == id);

            if (slot == null)
            {
                TempData["ErrorMessage"] = "Parking slot not found.";
                return RedirectToAction(nameof(Slots));
            }

            // Check if slot has active/confirmed reservations
            bool hasActiveBookings = slot.Bookings.Any(b => b.BookingStatus == "Confirmed" || b.BookingStatus == "Pending");
            if (hasActiveBookings)
            {
                TempData["ErrorMessage"] = $"Cannot delete Slot {slot.SlotNumber} because it has active/pending bookings.";
                return RedirectToAction(nameof(Slots));
            }

            _context.ParkingSlots.Remove(slot);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Parking Slot {slot.SlotNumber} deleted successfully.";
            return RedirectToAction(nameof(Slots));
        }

        // POST: /Admin/ToggleStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id, string newStatus)
        {
            var slot = await _context.ParkingSlots.FindAsync(id);
            if (slot != null)
            {
                slot.Status = newStatus;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Slot {slot.SlotNumber} status changed to {newStatus}.";
            }
            return RedirectToAction(nameof(Slots));
        }

        // GET: /Admin/Bookings
        [HttpGet]
        public async Task<IActionResult> Bookings()
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.ParkingSlot)
                .Include(b => b.Payment)
                .Include(b => b.Ticket)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(bookings);
        }

        // GET: /Admin/Users
        [HttpGet]
        public async Task<IActionResult> Users()
        {
            var users = await _context.Users
                .Include(u => u.Bookings)
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(users);
        }

        // GET: /Admin/Payments
        [HttpGet]
        public async Task<IActionResult> Payments()
        {
            var payments = await _context.Payments
                .Include(p => p.Booking!)
                    .ThenInclude(b => b.User)
                .Include(p => p.Booking!)
                    .ThenInclude(b => b.ParkingSlot)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return View(payments);
        }
    }
}
