using LoanCar.Domain;

namespace LoanCar.Application;

public interface IPricingStrategy
{
    decimal Calculate(Vehicle vehicle, double hours);
}

public class HourlyPricingStrategy : IPricingStrategy
{
    private static readonly Dictionary<CarClass, decimal> RatesPerHour = new()
    {
        { CarClass.Economy, 5m },
        { CarClass.Comfort, 10m },
        { CarClass.Premium, 20m },
        { CarClass.Cargo, 15m }
    };

    public decimal Calculate(Vehicle vehicle, double hours)
    {
        if (hours <= 0)
            return 0m;

        return RatesPerHour[vehicle.ClassType] * (decimal)hours;
    }
}

public class LongTermPricingStrategy : IPricingStrategy
{
    private readonly IPricingStrategy _basePricingStrategy = new HourlyPricingStrategy();
    private const double DiscountThresholdHours = 24d;
    private const decimal DiscountRate = 0.8m;

    public decimal Calculate(Vehicle vehicle, double hours)
    {
        var basePrice = _basePricingStrategy.Calculate(vehicle, hours);
        return hours >= DiscountThresholdHours ? basePrice * DiscountRate : basePrice;
    }
}
