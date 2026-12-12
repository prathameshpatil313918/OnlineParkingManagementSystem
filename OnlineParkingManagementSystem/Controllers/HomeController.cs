using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineParkingManagementSystem.Data;
using OnlineParkingManagementSystem.Models;
using OnlineParkingManagementSystem.ViewModels;

namespace OnlineParkingManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new HomeViewModel
            {
                TotalSlots = await _context.ParkingSlots.CountAsync(),
                AvailableSlots = await _context.ParkingSlots.CountAsync(s => s.Status == "Available"),
                OccupiedSlots = await _context.ParkingSlots.CountAsync(s => s.Status == "Occupied" || s.Status == "Booked"),
                FeaturedSlots = await _context.ParkingSlots.Take(6).ToListAsync()
            };

            // If user is logged in as regular customer, fetch their recent 3 bookings
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("User"))
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdStr, out int userId))
                {
                    viewModel.UserRecentBookings = await _context.Bookings
                        .Include(b => b.ParkingSlot)
                        .Include(b => b.Ticket)
                        .Where(b => b.UserId == userId)
                        .OrderByDescending(b => b.CreatedAt)
                        .Take(3)
                        .ToListAsync();
                }
            }

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
