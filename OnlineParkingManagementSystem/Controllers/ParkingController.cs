using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineParkingManagementSystem.Data;
using OnlineParkingManagementSystem.ViewModels;

namespace OnlineParkingManagementSystem.Controllers
{
    public class ParkingController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ParkingController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Parking/Index
        public async Task<IActionResult> Index(string? vehicleType, string? status)
        {
            var query = _context.ParkingSlots.AsQueryable();

            if (!string.IsNullOrEmpty(vehicleType) && vehicleType != "All")
            {
                query = query.Where(s => s.VehicleType == vehicleType);
            }

            if (!string.IsNullOrEmpty(status) && status != "All")
            {
                query = query.Where(s => s.Status == status);
            }

            var allSlots = await _context.ParkingSlots.ToListAsync();

            var viewModel = new ParkingSlotsViewModel
            {
                Slots = await query.OrderBy(s => s.SlotNumber).ToListAsync(),
                SelectedVehicleType = vehicleType ?? "All",
                SelectedStatus = status ?? "All",
                TotalCount = allSlots.Count,
                AvailableCount = allSlots.Count(s => s.Status == "Available"),
                BookedCount = allSlots.Count(s => s.Status == "Booked"),
                OccupiedCount = allSlots.Count(s => s.Status == "Occupied")
            };

            return View(viewModel);
        }

        // GET: /Parking/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var slot = await _context.ParkingSlots
                .Include(s => s.Bookings)
                .FirstOrDefaultAsync(m => m.SlotId == id);

            if (slot == null)
            {
                return NotFound();
            }

            return View(slot);
        }
    }
}
