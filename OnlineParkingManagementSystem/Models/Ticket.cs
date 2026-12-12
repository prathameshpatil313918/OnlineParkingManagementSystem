using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineParkingManagementSystem.Models
{
    public class Ticket
    {
        [Key]
        public int TicketId { get; set; }

        [Required]
        public int BookingId { get; set; }

        [Required]
        [StringLength(50)]
        public string TicketNumber { get; set; } = string.Empty;

        public DateTime GeneratedAt { get; set; } = DateTime.Now;

        public DateTime? VehicleEnteredAt { get; set; }

        public DateTime? VehicleExitedAt { get; set; }

        public bool IsVehicleEntered { get; set; } = false;

        public bool IsVehicleExited { get; set; } = false;

        [StringLength(100)]
        public string? CheckedBy { get; set; }

        // Navigation
        [ForeignKey("BookingId")]
        public virtual Booking? Booking { get; set; }
    }
}
