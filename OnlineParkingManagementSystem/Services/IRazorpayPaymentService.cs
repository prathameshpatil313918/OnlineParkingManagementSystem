namespace OnlineParkingManagementSystem.Services
{
    public class RazorpayOrderResult
    {
        public string OrderId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "INR";
        public bool Success { get; set; } = true;
        public string? ErrorMessage { get; set; }
    }

    public class RazorpayCaptureResult
    {
        public bool IsSuccess { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
        public string? PaymentId { get; set; }
        public string? OrderId { get; set; }
    }

    public interface IRazorpayPaymentService
    {
        bool IsConfigured();
        RazorpayOrderResult CreateOrder(int bookingId, decimal amount, string currency = "INR");
        bool VerifyPaymentSignature(string orderId, string paymentId, string signature);
        RazorpayCaptureResult VerifyPaymentCaptured(string paymentId, string orderId);
        string GetPublicKey();
    }
}
