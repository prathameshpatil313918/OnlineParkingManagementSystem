using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineParkingManagementSystem.Models
{
    public class Payment
    {
        [Key]
        public int PaymentId { get; set; }

        [Required]
        public int BookingId { get; set; }

        [Required]
        [StringLength(100)]
        public string RazorpayOrderId { get; set; } = string.Empty;

        [StringLength(100)]
        public string? RazorpayPaymentId { get; set; }

        [StringLength(255)]
        public string? RazorpaySignature { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(10)]
        public string Currency { get; set; } = "INR";

        [Required]
        [StringLength(30)]
        public string PaymentStatus { get; set; } = "Pending";

        public DateTime PaymentDate { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("BookingId")]
        public virtual Booking? Booking { get; set; }
    }
}
