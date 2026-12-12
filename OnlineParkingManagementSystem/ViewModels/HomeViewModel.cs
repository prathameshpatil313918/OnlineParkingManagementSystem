using OnlineParkingManagementSystem.Models;

namespace OnlineParkingManagementSystem.ViewModels
{
    public class HomeViewModel
    {
        public int TotalSlots { get; set; }
        public int AvailableSlots { get; set; }
        public int OccupiedSlots { get; set; }
        public List<ParkingSlot> FeaturedSlots { get; set; } = new List<ParkingSlot>();
        public List<Booking> UserRecentBookings { get; set; } = new List<Booking>();
    }
}
