using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineParkingManagementSystem.Data;

namespace OnlineParkingManagementSystem.Controllers
{
    [Authorize]
    public class TicketController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TicketController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Ticket/ViewTicket/5
        [HttpGet]
        public async Task<IActionResult> ViewTicket(int id)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.User)
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.ParkingSlot)
                .Include(t => t.Booking!)
                    .ThenInclude(b => b.Payment)
                .FirstOrDefaultAsync(t => t.TicketId == id);

            if (ticket == null || ticket.Booking == null)
            {
                TempData["ErrorMessage"] = "Parking ticket not found.";
                return RedirectToAction("Index", "Home");
            }

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isStaff = User.IsInRole("Admin") || User.IsInRole("TicketChecker");

            if (!isStaff && ticket.Booking.UserId.ToString() != userIdStr)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            return View(ticket);
        }
    }
}
