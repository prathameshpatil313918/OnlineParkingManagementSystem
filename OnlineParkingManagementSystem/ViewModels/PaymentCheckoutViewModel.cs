namespace OnlineParkingManagementSystem.ViewModels
{
    public class PaymentCheckoutViewModel
    {
        public int BookingId { get; set; }
        public string SlotNumber { get; set; } = string.Empty;
        public string VehicleNumber { get; set; } = string.Empty;
        public string VehicleType { get; set; } = "Car";
        public DateTime BookingDate { get; set; }
        public DateTime EntryTime { get; set; }
        public DateTime ExitTime { get; set; }
        public int DurationHours { get; set; }
        public decimal Amount { get; set; }
        public long AmountInPaise => (long)(Amount * 100);

        // Razorpay integration keys
        public string RazorpayKeyId { get; set; } = string.Empty;
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string Currency { get; set; } = "INR";

        // Customer details
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerMobile { get; set; } = string.Empty;

        public bool IsConfigured { get; set; } = true;
        public string? ConfigurationErrorMessage { get; set; }
    }
}
