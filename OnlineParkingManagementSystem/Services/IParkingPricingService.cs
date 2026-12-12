namespace OnlineParkingManagementSystem.Services
{
    public class PriceCalculationResult
    {
        public int DurationHours { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public string DurationText => $"{DurationHours} {(DurationHours == 1 ? "Hour" : "Hours")}";
    }

    public interface IParkingPricingService
    {
        PriceCalculationResult CalculatePrice(decimal hourlyRate, DateTime entryTime, DateTime exitTime);
        PriceCalculationResult CalculatePrice(string vehicleType, decimal? customRate, DateTime entryTime, DateTime exitTime);
    }
}
