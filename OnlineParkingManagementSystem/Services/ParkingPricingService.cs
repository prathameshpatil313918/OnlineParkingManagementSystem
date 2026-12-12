namespace OnlineParkingManagementSystem.Services
{
    public class ParkingPricingService : IParkingPricingService
    {
        public PriceCalculationResult CalculatePrice(decimal hourlyRate, DateTime entryTime, DateTime exitTime)
        {
            if (exitTime <= entryTime)
            {
                exitTime = entryTime.AddHours(1);
            }

            double totalHours = (exitTime - entryTime).TotalHours;
            int durationHours = Math.Max(1, (int)Math.Ceiling(totalHours));

            decimal subtotal = durationHours * hourlyRate;
            decimal discount = 0m;

            // 10% discount reward for long parking (6 hours or more)
            if (durationHours >= 6)
            {
                discount = Math.Round(subtotal * 0.10m, 2);
            }

            decimal finalAmount = subtotal - discount;

            return new PriceCalculationResult
            {
                DurationHours = durationHours,
                HourlyRate = hourlyRate,
                Subtotal = subtotal,
                DiscountAmount = discount,
                FinalAmount = finalAmount
            };
        }

        public PriceCalculationResult CalculatePrice(string vehicleType, decimal? customRate, DateTime entryTime, DateTime exitTime)
        {
            decimal rate = customRate ?? GetDefaultRateByVehicleType(vehicleType);
            return CalculatePrice(rate, entryTime, exitTime);
        }

        private decimal GetDefaultRateByVehicleType(string vehicleType)
        {
            return vehicleType?.ToLower() switch
            {
                "bike" or "two wheeler" => 20.00m,
                "suv" or "premium" => 80.00m,
                _ => 50.00m
            };
        }
    }
}
