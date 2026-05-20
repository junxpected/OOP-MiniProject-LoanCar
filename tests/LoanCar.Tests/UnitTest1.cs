using LoanCar.Application;
using LoanCar.Domain;
using LoanCar.Infrastructure;

namespace LoanCar.Tests;

public class DomainInvariantTests
{
    [Fact]
    public void Location_Distance_IsCorrect()
    {
        var a = new Location(0, 0);
        var b = new Location(3, 4);
        Assert.Equal(5, a.CalculateDistanceTo(b));
    }

    [Fact]
    public void User_ExperienceRule_Works()
    {
        Assert.False(new User("Новачок", 1).CanRentPremiumOrCargo());
        Assert.True(new User("Профі", 3).CanRentPremiumOrCargo());
    }

    [Fact]
    public void Rental_CancelOnlyActive_ThrowsForCompleted()
    {
        var user = new User("U", 3);
        var car = new ElectricCar("AA", "Tesla", CarClass.Premium, new Location(0, 0), 70, 300);
        var rental = new Rental(user, car, new Location(0, 0), DateTime.UtcNow.AddHours(-1));
        rental.Complete(DateTime.UtcNow, 100m);
        Assert.Throws<InvalidOperationException>(() => rental.Cancel());
    }
}

public class RentalServiceRulesTests
{
    private static (RentalService service, User user) CreateSut(IPricingStrategy? pricing = null)
    {
        var state = new AppState
        {
            Users = [new User("Новачок", 1), new User("Профі", 5)],
            Vehicles =
            [
                new ElectricCar("AA0001AA", "Leaf", CarClass.Economy, new Location(1, 1), 80, 200),
                new ElectricCar("CC0003CC", "Tesla", CarClass.Premium, new Location(10, 10), 80, 400)
            ],
            Rentals = []
        };
        var store = new JsonAppStateStore(Path.GetTempFileName());
        var context = new AppDataContext(state, store);
        var userRepo = new UserRepository(context);
        var vehicleRepo = new VehicleRepository(context);
        var rentalRepo = new RentalRepository(context);
        var service = new RentalService(vehicleRepo, rentalRepo, userRepo, pricing ?? new HourlyPricingStrategy());
        return (service, userRepo.GetByName("Профі")!);
    }

    [Fact]
    public void Book_NovicePremium_Rejected()
    {
        var (service, _) = CreateSut();
        var novice = new User("Новачок 2", 0);
        var result = service.BookNearestCar(novice, CarClass.Premium, new Location(0, 0));
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Book_SecondActiveRental_Rejected()
    {
        var (service, user) = CreateSut();
        Assert.True(service.BookNearestCar(user, CarClass.Economy, new Location(0, 0)).IsSuccess);
        var second = service.BookNearestCar(user, CarClass.Economy, new Location(0, 0));
        Assert.False(second.IsSuccess);
    }

    [Fact]
    public void Return_OnlyActiveRental_Allowed()
    {
        var (service, user) = CreateSut();
        var booked = service.BookNearestCar(user, CarClass.Economy, new Location(0, 0)).Value!;
        Assert.True(service.ReturnCar(booked.Id, new Location(2, 2)).IsSuccess);
        var again = service.ReturnCar(booked.Id, new Location(2, 2));
        Assert.False(again.IsSuccess);
    }

    [Fact]
    public void Cancel_AllowedOnlyFirst15Minutes()
    {
        var user = new User("Профі", 5, Guid.NewGuid(), true);
        var car = new ElectricCar("OLD1", "Old", CarClass.Economy, new Location(0, 0), 80, 200, false);
        var oldRental = new Rental(user, car, new Location(0, 0), DateTime.UtcNow.AddMinutes(-16));
        var state = new AppState
        {
            Users = [user],
            Vehicles = [car],
            Rentals = [oldRental]
        };
        var context = new AppDataContext(state, new JsonAppStateStore(Path.GetTempFileName()));
        var service = new RentalService(
            new VehicleRepository(context),
            new RentalRepository(context),
            new UserRepository(context),
            new HourlyPricingStrategy());

        var result = service.CancelRental(oldRental.Id);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Query_TopClasses_ReturnsData()
    {
        var (service, user) = CreateSut();
        var rental = service.BookNearestCar(user, CarClass.Economy, new Location(0, 0)).Value!;
        service.ReturnCar(rental.Id, new Location(1, 1));
        Assert.NotEmpty(service.GetTopCarClasses());
    }
}

public class PricingStrategyTests
{
    [Fact]
    public void HourlyPricing_WorksForEconomy()
    {
        var strategy = new HourlyPricingStrategy();
        var car = new ElectricCar("AA", "Leaf", CarClass.Economy, new Location(0, 0), 100, 200);
        Assert.Equal(10m, strategy.Calculate(car, 2));
    }

    [Fact]
    public void LongTermPricing_AppliesDiscount()
    {
        var strategy = new LongTermPricingStrategy();
        var car = new ElectricCar("AA", "Leaf", CarClass.Economy, new Location(0, 0), 100, 200);
        Assert.Equal(96m, strategy.Calculate(car, 24));
    }
}

public class PersistenceTests
{
    [Fact]
    public async Task JsonStore_SaveAndLoad_Works()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        try
        {
            var store = new JsonAppStateStore(path);
            var initial = new AppState
            {
                Users = [new User("Тест", 4)],
                Vehicles = [new ElectricCar("AA11", "Leaf", CarClass.Economy, new Location(0, 0), 70, 200)],
                Rentals = []
            };
            await store.SaveAsync(initial);
            var loaded = await store.LoadAsync();
            Assert.Single(loaded.Users);
            Assert.Single(loaded.Vehicles);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task JsonStore_MissingFile_ReturnsEmptyState()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        var store = new JsonAppStateStore(path);
        var loaded = await store.LoadAsync();
        Assert.Empty(loaded.Users);
        Assert.Empty(loaded.Vehicles);
    }

    [Fact]
    public async Task JsonStore_InvalidJson_ThrowsInvalidData()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path, "{ broken json");
            var store = new JsonAppStateStore(path);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.LoadAsync());
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task JsonStore_DuplicateLicensePlate_Throws()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path,
                """
                {
                  "users": [],
                  "vehicles": [
                    { "type": "ElectricCar", "licensePlate":"AA", "model":"A", "classType":0, "x":0, "y":0, "isAvailable":true, "batteryPercentage":50, "maxRangeKm":100, "currentFuelLiters":null, "fuelConsumptionPer100Km":null },
                    { "type": "ElectricCar", "licensePlate":"AA", "model":"B", "classType":0, "x":0, "y":0, "isAvailable":true, "batteryPercentage":60, "maxRangeKm":100, "currentFuelLiters":null, "fuelConsumptionPer100Km":null }
                  ],
                  "rentals": []
                }
                """);
            var store = new JsonAppStateStore(path);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.LoadAsync());
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
