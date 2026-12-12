using OnlineParkingManagementSystem.Models;

namespace OnlineParkingManagementSystem.ViewModels
{
    public class ParkingSlotsViewModel
    {
        public List<ParkingSlot> Slots { get; set; } = new List<ParkingSlot>();
        public string? SelectedVehicleType { get; set; }
        public string? SelectedStatus { get; set; }
        public int TotalCount { get; set; }
        public int AvailableCount { get; set; }
        public int BookedCount { get; set; }
        public int OccupiedCount { get; set; }
    }
}
