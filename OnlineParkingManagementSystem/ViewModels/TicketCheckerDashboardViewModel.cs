using OnlineParkingManagementSystem.Models;

namespace OnlineParkingManagementSystem.ViewModels
{
    public class TicketCheckerDashboardViewModel
    {
        public string? SearchTerm { get; set; }

        public int TodayTotalBookings { get; set; }
        public int CurrentlyParkedCount { get; set; }
        public int ExitedTodayCount { get; set; }
        public int PendingArrivalsCount { get; set; }

        public List<Ticket> SearchResults { get; set; } = new();
        public List<Ticket> TodayTickets { get; set; } = new();
    }
}
