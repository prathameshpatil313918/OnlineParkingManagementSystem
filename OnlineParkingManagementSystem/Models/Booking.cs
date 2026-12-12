using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineParkingManagementSystem.Models
{
    public class Booking
    {
        [Key]
        public int BookingId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int SlotId { get; set; }

        [Required]
        [StringLength(20)]
        public string VehicleNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string VehicleType { get; set; } = "Car";

        [Required]
        public DateTime BookingDate { get; set; }

        [Required]
        public DateTime EntryTime { get; set; }

        [Required]
        public DateTime ExitTime { get; set; }

        [Required]
        public int DurationHours { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        [StringLength(30)]
        public string BookingStatus { get; set; } = "Pending";

        [Required]
        [StringLength(30)]
        public string PaymentStatus { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("UserId")]
        public virtual User? User { get; set; }

        [ForeignKey("SlotId")]
        public virtual ParkingSlot? ParkingSlot { get; set; }

        public virtual Payment? Payment { get; set; }
        public virtual Ticket? Ticket { get; set; }
    }
}
