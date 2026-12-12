using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace OnlineParkingManagementSystem.ViewModels
{
    public class BookingCreateViewModel
    {
        [Required(ErrorMessage = "Please select a parking slot.")]
        [Display(Name = "Parking Slot")]
        public int SlotId { get; set; }

        public string SlotNumber { get; set; } = string.Empty;
        public decimal HourlyRate { get; set; }
        public string LocationFloor { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vehicle number is required.")]
        [RegularExpression(@"^[A-Za-z0-9\s\-]{4,15}$", ErrorMessage = "Please enter a valid vehicle registration number (e.g. MH12AB1234).")]
        [Display(Name = "Vehicle Registration Number")]
        public string VehicleNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select vehicle type.")]
        [Display(Name = "Vehicle Type")]
        public string VehicleType { get; set; } = "Car";

        [Required(ErrorMessage = "Booking date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Booking Date")]
        public DateTime BookingDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Entry time is required.")]
        [Display(Name = "Entry Time")]
        public string EntryTime { get; set; } = DateTime.Now.ToString("HH:00");

        [Required(ErrorMessage = "Exit time is required.")]
        [Display(Name = "Exit Time")]
        public string ExitTime { get; set; } = DateTime.Now.AddHours(2).ToString("HH:00");

        [Display(Name = "Duration (Hours)")]
        public int DurationHours { get; set; } = 2;

        [Display(Name = "Total Amount (INR)")]
        public decimal TotalAmount { get; set; }

        public List<SelectListItem> AvailableSlotsList { get; set; } = new List<SelectListItem>();
    }
}
