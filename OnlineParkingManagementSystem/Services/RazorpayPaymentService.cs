using System.Security.Cryptography;
using System.Text;
using Razorpay.Api;

namespace OnlineParkingManagementSystem.Services
{
    public class RazorpayPaymentService : IRazorpayPaymentService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<RazorpayPaymentService> _logger;
        private readonly string _keyId;
        private readonly string _keySecret;

        public RazorpayPaymentService(IConfiguration configuration, ILogger<RazorpayPaymentService> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _keyId = (_configuration["Razorpay:KeyId"] ?? string.Empty).Trim();
            _keySecret = (_configuration["Razorpay:KeySecret"] ?? string.Empty).Trim();
        }

        public string GetPublicKey() => _keyId;

        public bool IsConfigured()
        {
            return !string.IsNullOrWhiteSpace(_keyId) &&
                   !_keyId.Contains("YOUR_KEY_ID", StringComparison.OrdinalIgnoreCase) &&
                   !string.IsNullOrWhiteSpace(_keySecret) &&
                   !_keySecret.Contains("YOUR_KEY_SECRET", StringComparison.OrdinalIgnoreCase);
        }

        public RazorpayOrderResult CreateOrder(int bookingId, decimal amount, string currency = "INR")
        {
            if (!IsConfigured())
            {
                _logger.LogError("Razorpay API keys are missing or invalid in appsettings.json. Cannot create order for Booking #{BookingId}.", bookingId);
                return new RazorpayOrderResult
                {
                    OrderId = string.Empty,
                    Amount = amount,
                    Currency = currency,
                    Success = false,
                    ErrorMessage = "Razorpay Test Mode API keys are not configured. Please specify a valid KeyId (e.g. rzp_test_...) and KeySecret in appsettings.json."
                };
            }

            long amountInPaise = (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);

            try
            {
                var client = new RazorpayClient(_keyId, _keySecret);
                var options = new Dictionary<string, object>
                {
                    { "amount", amountInPaise },
                    { "currency", currency },
                    { "receipt", $"rcpt_bkg_{bookingId}" },
                    { "payment_capture", 1 }
                };

                Order order = client.Order.Create(options);
                string orderId = order["id"]?.ToString() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(orderId))
                {
                    throw new InvalidOperationException("Razorpay API returned an empty order ID.");
                }

                _logger.LogInformation("Successfully created Razorpay order {OrderId} for Booking #{BookingId} (Amount: {Amount} {Currency}).",
                    orderId, bookingId, amount, currency);

                return new RazorpayOrderResult
                {
                    OrderId = orderId,
                    Amount = amount,
                    Currency = currency,
                    Success = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Razorpay Order for Booking #{BookingId}", bookingId);
                return new RazorpayOrderResult
                {
                    OrderId = string.Empty,
                    Amount = amount,
                    Currency = currency,
                    Success = false,
                    ErrorMessage = $"Razorpay order creation failed: {ex.Message}"
                };
            }
        }

        public bool VerifyPaymentSignature(string orderId, string paymentId, string signature)
        {
            if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(paymentId) || string.IsNullOrWhiteSpace(signature))
            {
                _logger.LogWarning("Payment signature verification failed: orderId, paymentId, or signature is missing.");
                return false;
            }

            if (!IsConfigured())
            {
                _logger.LogError("Payment signature verification failed: Razorpay API keys are not configured.");
                return false;
            }

            try
            {
                // Official Razorpay HMAC-SHA256 signature verification:
                // Signature = HMAC-SHA256(order_id + "|" + payment_id, KeySecret)
                string payload = $"{orderId}|{paymentId}";
                using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_keySecret));
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                string expectedSignature = Convert.ToHexString(hash).ToLowerInvariant();

                bool isValid = string.Equals(expectedSignature, signature.Trim(), StringComparison.OrdinalIgnoreCase);

                if (isValid)
                {
                    _logger.LogInformation("Razorpay signature verified successfully for Order {OrderId}, Payment {PaymentId}.", orderId, paymentId);
                }
                else
                {
                    _logger.LogWarning("Razorpay signature mismatch for Order {OrderId}. Expected: {Expected}, Received: {Received}",
                        orderId, expectedSignature, signature);
                }

                return isValid;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during Razorpay signature verification for Order {OrderId}", orderId);
                return false;
            }
        }

        public RazorpayCaptureResult VerifyPaymentCaptured(string paymentId, string orderId)
        {
            if (string.IsNullOrWhiteSpace(paymentId))
            {
                return new RazorpayCaptureResult
                {
                    IsSuccess = false,
                    Status = "EmptyPaymentId",
                    ErrorMessage = "Payment ID is missing."
                };
            }

            if (!IsConfigured())
            {
                return new RazorpayCaptureResult
                {
                    IsSuccess = false,
                    Status = "Unconfigured",
                    ErrorMessage = "Razorpay API keys are not configured.",
                    PaymentId = paymentId,
                    OrderId = orderId
                };
            }

            try
            {
                var client = new RazorpayClient(_keyId, _keySecret);
                Razorpay.Api.Payment payment = client.Payment.Fetch(paymentId);

                if (payment == null)
                {
                    _logger.LogWarning("Razorpay API returned null for Payment {PaymentId}.", paymentId);
                    return new RazorpayCaptureResult
                    {
                        IsSuccess = false,
                        Status = "NotFound",
                        ErrorMessage = $"Payment {paymentId} could not be retrieved from Razorpay.",
                        PaymentId = paymentId,
                        OrderId = orderId
                    };
                }

                string fetchedOrderId = payment["order_id"]?.ToString() ?? string.Empty;
                string status = payment["status"]?.ToString() ?? string.Empty;

                // Validate order ID association
                if (!string.IsNullOrEmpty(orderId) && !string.Equals(fetchedOrderId, orderId, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Payment mismatch: Payment {PaymentId} is for order {FetchedOrder}, expected {ExpectedOrder}.",
                        paymentId, fetchedOrderId, orderId);
                    return new RazorpayCaptureResult
                    {
                        IsSuccess = false,
                        Status = status,
                        ErrorMessage = "Payment order ID mismatch. This payment does not belong to the current booking order.",
                        PaymentId = paymentId,
                        OrderId = orderId
                    };
                }

                if (string.Equals(status, "captured", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("Payment {PaymentId} status confirmed as 'captured' via Razorpay API.", paymentId);
                    return new RazorpayCaptureResult
                    {
                        IsSuccess = true,
                        Status = "captured",
                        PaymentId = paymentId,
                        OrderId = orderId
                    };
                }

                // If payment is authorized, capture it
                if (string.Equals(status, "authorized", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var captureOptions = new Dictionary<string, object>
                        {
                            { "amount", payment["amount"] },
                            { "currency", payment["currency"] ?? "INR" }
                        };
                        var capturedPayment = payment.Capture(captureOptions);
                        string newStatus = capturedPayment["status"]?.ToString() ?? string.Empty;

                        if (string.Equals(newStatus, "captured", StringComparison.OrdinalIgnoreCase))
                        {
                            _logger.LogInformation("Payment {PaymentId} was authorized and has now been captured.", paymentId);
                            return new RazorpayCaptureResult
                            {
                                IsSuccess = true,
                                Status = "captured",
                                PaymentId = paymentId,
                                OrderId = orderId
                            };
                        }
                    }
                    catch (Exception capEx)
                    {
                        _logger.LogError(capEx, "Failed to capture authorized payment {PaymentId}", paymentId);
                    }
                }

                _logger.LogWarning("Payment {PaymentId} status is '{Status}', not 'captured'.", paymentId, status);
                return new RazorpayCaptureResult
                {
                    IsSuccess = false,
                    Status = status,
                    ErrorMessage = $"Payment has status '{status}'. Only fully captured payments can confirm bookings.",
                    PaymentId = paymentId,
                    OrderId = orderId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payment capture with Razorpay API for Payment {PaymentId}", paymentId);
                return new RazorpayCaptureResult
                {
                    IsSuccess = false,
                    Status = "ApiError",
                    ErrorMessage = $"Failed to verify payment with Razorpay: {ex.Message}",
                    PaymentId = paymentId,
                    OrderId = orderId
                };
            }
        }
    }
}
