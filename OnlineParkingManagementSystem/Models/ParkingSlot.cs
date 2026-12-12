using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineParkingManagementSystem.Models
{
    public class ParkingSlot
    {
        [Key]
        public int SlotId { get; set; }

        [Required]
        [StringLength(20)]
        public string SlotNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string VehicleType { get; set; } = "Car";

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal HourlyRate { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Available";

        [StringLength(100)]
        public string? LocationFloor { get; set; } = "Ground Floor";

        // Navigation property
        public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}
