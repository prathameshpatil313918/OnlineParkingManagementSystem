using OnlineParkingManagementSystem.Models;

namespace OnlineParkingManagementSystem.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalSlots { get; set; }
        public int AvailableSlots { get; set; }
        public int OccupiedSlots { get; set; }
        public int BookedSlots { get; set; }

        public int TotalBookings { get; set; }
        public int TotalUsers { get; set; }
        public int TotalPaymentsCount { get; set; }
        public decimal TotalRevenue { get; set; }

        public int TodayBookingsCount { get; set; }
        public decimal TodayRevenue { get; set; }

        public List<Booking> RecentBookings { get; set; } = new List<Booking>();
        public List<Payment> RecentPayments { get; set; } = new List<Payment>();
        public List<User> RecentUsers { get; set; } = new List<User>();
        public List<ParkingSlot> SlotsSummary { get; set; } = new List<ParkingSlot>();
    }
}
