using LoanCar.Application;
using LoanCar.Domain;
using LoanCar.Infrastructure;
using Moq;

namespace LoanCar.Tests;

public sealed class FixedClock : IClock
{
    public DateTime UtcNow { get; set; }
}

public class DomainUnitTests
{
    [Fact] public void Distance_CalculatesCorrectly() => Assert.Equal(5, new Location(0, 0).CalculateDistanceTo(new Location(3, 4)));

    [Theory]
    [InlineData("", 1)]
    [InlineData("  ", 2)]
    public void User_InvalidName_Throws(string name, int years) => Assert.Throws<ArgumentException>(() => new User(name, years));

    [Fact] public void User_NegativeExperience_Throws() => Assert.Throws<ArgumentOutOfRangeException>(() => new User("A", -1));

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(10, true)]
    public void User_PremiumAccessRule_Works(int experience, bool expected) => Assert.Equal(expected, new User("U", experience).CanRentPremiumOrCargo());

    [Fact] public void Vehicle_Book_SetsUnavailable() { var car = BuildCar(); car.Book(); Assert.False(car.IsAvailable); }
    [Fact] public void Vehicle_CompleteRental_SetsAvailableAndLocation() { var car = BuildCar(); var l = new Location(8, 9); car.Book(); car.CompleteRental(l); Assert.True(car.IsAvailable); Assert.Equal(8, car.CurrentLocation.X); }
    [Fact] public void Rental_Complete_Twice_Throws() { var r = BuildRental(); r.Complete(DateTime.UtcNow.AddHours(1), 10); Assert.Throws<InvalidOperationException>(() => r.Complete(DateTime.UtcNow.AddHours(2), 20)); }
    [Fact] public void Rental_Complete_WithInvalidEndDate_Throws() => Assert.Throws<ArgumentException>(() => BuildRental().Complete(DateTime.UtcNow.AddHours(-1), 0));
    [Fact] public void Rental_Cancel_AfterComplete_Throws() { var r = BuildRental(); r.Complete(DateTime.UtcNow.AddHours(1), 10); Assert.Throws<InvalidOperationException>(() => r.Cancel()); }

    private static ElectricCar BuildCar() => new("AA", "Leaf", CarClass.Economy, new Location(0, 0), 80, 200);
    private static Rental BuildRental() => new(new User("U", 3), BuildCar(), new Location(1, 1), DateTime.UtcNow);
}

public class PricingStrategyUnitTests
{
    [Theory]
    [InlineData(CarClass.Economy, 2, 10)]
    [InlineData(CarClass.Comfort, 2, 20)]
    [InlineData(CarClass.Premium, 2, 40)]
    [InlineData(CarClass.Cargo, 2, 30)]
    public void HourlyPricing_ReturnsExpected(CarClass carClass, double hours, decimal expected)
    {
        var car = new ElectricCar("A1", "Car", carClass, new Location(0, 0), 90, 300);
        var strategy = new HourlyPricingStrategy();
        Assert.Equal(expected, strategy.Calculate(car, hours));
    }

    [Fact] public void HourlyPricing_ZeroHours_ReturnsZero() => Assert.Equal(0m, new HourlyPricingStrategy().Calculate(new ElectricCar("A1", "Car", CarClass.Economy, new Location(0, 0), 90, 300), 0));
    [Fact] public void LongTermPricing_AppliesDiscountAt24Hours() => Assert.Equal(96m, new LongTermPricingStrategy().Calculate(new ElectricCar("A1", "Car", CarClass.Economy, new Location(0, 0), 90, 300), 24));
}

public class RentalServiceUnitTests
{
    [Fact]
    public void Book_NovicePremium_ReturnsFailure()
    {
        var service = BuildServiceWithData(out _, out _, DateTime.UtcNow, out _);
        var novice = new User("Novice", 0);
        var result = service.BookNearestCar(novice, CarClass.Premium, new Location(0, 0));
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Book_UserWithActiveRental_ReturnsFailure()
    {
        var service = BuildServiceWithData(out var pro, out _, DateTime.UtcNow, out _);
        Assert.True(service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).IsSuccess);
        Assert.False(service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).IsSuccess);
    }

    [Fact]
    public void Book_NoAvailableInClass_ReturnsFailure()
    {
        var service = BuildServiceWithData(out var pro, out var context, DateTime.UtcNow, out _);
        foreach (var vehicle in context.Vehicles.Where(v => v.ClassType == CarClass.Economy)) vehicle.Book();
        var result = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0));
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Book_UsesNearestVehicle()
    {
        var service = BuildServiceWithData(out var pro, out _, DateTime.UtcNow, out _);
        var rental = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        Assert.Equal("NEAR1", rental.Vehicle.LicensePlate);
    }

    [Fact]
    public void Return_MissingRental_ReturnsFailure()
    {
        var service = BuildServiceWithData(out _, out _, DateTime.UtcNow, out _);
        Assert.False(service.ReturnCar(Guid.NewGuid(), new Location(0, 0)).IsSuccess);
    }

    [Fact]
    public void Return_CompletedRental_ReturnsFailure()
    {
        var now = DateTime.UtcNow;
        var service = BuildServiceWithData(out var pro, out _, now, out var clock);
        var rental = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        clock.UtcNow = clock.UtcNow.AddHours(1);
        Assert.True(service.ReturnCar(rental.Id, new Location(1, 1)).IsSuccess);
        Assert.False(service.ReturnCar(rental.Id, new Location(1, 1)).IsSuccess);
    }

    [Fact]
    public void Return_TooLongRental_ReturnsFailure()
    {
        var service = BuildServiceWithData(out var pro, out _, DateTime.UtcNow, out var clock);
        var rental = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        clock.UtcNow = clock.UtcNow.AddDays(Rental.MaxRentalDays + 1);
        Assert.False(service.ReturnCar(rental.Id, new Location(2, 2)).IsSuccess);
    }

    [Fact]
    public void Cancel_After15Minutes_ReturnsFailure()
    {
        var service = BuildServiceWithData(out var pro, out _, DateTime.UtcNow, out var clock);
        var rental = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        clock.UtcNow = clock.UtcNow.AddMinutes(16);
        Assert.False(service.CancelRental(rental.Id).IsSuccess);
    }

    [Fact]
    public void Cancel_Within15Minutes_Succeeds()
    {
        var service = BuildServiceWithData(out var pro, out _, DateTime.UtcNow, out var clock);
        var rental = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        clock.UtcNow = clock.UtcNow.AddMinutes(5);
        Assert.True(service.CancelRental(rental.Id).IsSuccess);
    }

    [Fact]
    public void Queries_WorkOnEmptyCollections()
    {
        var service = BuildServiceWithData(out _, out _, DateTime.UtcNow, out _, withVehicles: false);
        Assert.Empty(service.GetActiveRentals());
        Assert.Empty(service.GetTopCarClasses());
        Assert.Empty(service.GetRevenueByClass());
        Assert.Empty(service.GetLowRangeVehicles());
    }

    [Fact]
    public void Mocks_VerifyServiceTouchesDependencies()
    {
        var clock = new FixedClock { UtcNow = DateTime.UtcNow };
        var user = new User("Pro", 5);
        var vehicle = new ElectricCar("N1", "Leaf", CarClass.Economy, new Location(0, 0), 80, 200);
        var userRepo = new Mock<IUserRepository>();
        var vehicleRepo = new Mock<IVehicleRepository>();
        var rentalRepo = new Mock<IRentalRepository>();
        var pricing = new Mock<IPricingStrategy>();
        pricing.Setup(p => p.Calculate(It.IsAny<Vehicle>(), It.IsAny<double>())).Returns(10m);
        vehicleRepo.Setup(r => r.GetAllAvailable(CarClass.Economy)).Returns(new List<Vehicle> { vehicle });
        rentalRepo.Setup(r => r.GetAll()).Returns(new List<Rental>());
        Rental? captured = null;
        rentalRepo.Setup(r => r.Add(It.IsAny<Rental>())).Callback<Rental>(r => captured = r);
        rentalRepo.Setup(r => r.GetById(It.IsAny<Guid>())).Returns(() => captured);
        var service = new RentalService(vehicleRepo.Object, rentalRepo.Object, userRepo.Object, pricing.Object, clock);

        var booked = service.BookNearestCar(user, CarClass.Economy, new Location(0, 0)).Value!;
        clock.UtcNow = clock.UtcNow.AddHours(2);
        service.ReturnCar(booked.Id, new Location(1, 1));

        rentalRepo.Verify(r => r.Add(It.IsAny<Rental>()), Times.Once);
        rentalRepo.Verify(r => r.Update(It.IsAny<Rental>()), Times.Once);
        vehicleRepo.Verify(v => v.Update(It.IsAny<Vehicle>()), Times.Exactly(2));
    }

    private static RentalService BuildServiceWithData(out User pro, out AppDataContext context, DateTime now, out FixedClock clock, bool withVehicles = true)
    {
        clock = new FixedClock { UtcNow = now };
        var novice = new User("Novice", 1);
        pro = new User("Pro", 5);
        var vehicles = withVehicles
            ? new List<Vehicle>
            {
                new ElectricCar("NEAR1", "Leaf", CarClass.Economy, new Location(1, 1), 80, 200),
                new ElectricCar("FAR1", "Leaf2", CarClass.Economy, new Location(9, 9), 80, 200),
                new ElectricCar("PREM1", "Tesla", CarClass.Premium, new Location(5, 5), 80, 400)
            }
            : [];

        context = new AppDataContext(new AppState { Users = [novice, pro], Vehicles = vehicles, Rentals = [] }, new JsonAppStateStore(Path.GetTempFileName()));
        return new RentalService(new VehicleRepository(context), new RentalRepository(context), new UserRepository(context), new HourlyPricingStrategy(), clock);
    }
}

public class IntegrationTests
{
    [Fact]
    public async Task SaveReload_PreservesUsersVehiclesRentals()
    {
        var (path, context, service, pro) = await BuildFreshSystemAsync();
        var rental = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        await context.SaveAsync();

        var reloaded = await AppDataContext.CreateAsync(new JsonAppStateStore(path));
        Assert.Equal(context.Users.Count, reloaded.Users.Count);
        Assert.Equal(context.Vehicles.Count, reloaded.Vehicles.Count);
        Assert.Single(reloaded.Rentals, r => r.Id == rental.Id);
        File.Delete(path);
    }

    [Fact]
    public async Task SaveReload_AllowsFurtherBusinessOperations()
    {
        var (path, context, service, pro) = await BuildFreshSystemAsync();
        var rental = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        await context.SaveAsync();

        var reloadedContext = await AppDataContext.CreateAsync(new JsonAppStateStore(path));
        var reloadedService = CreateService(reloadedContext, DateTime.UtcNow.AddHours(2));
        Assert.True(reloadedService.ReturnCar(rental.Id, new Location(1, 1)).IsSuccess);
        File.Delete(path);
    }

    [Fact]
    public async Task MissingFile_LoadsEmptyThenSeeds()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        var context = await AppDataContext.CreateAsync(new JsonAppStateStore(path));
        Assert.NotEmpty(context.Users);
        Assert.NotEmpty(context.Vehicles);
        if (File.Exists(path)) File.Delete(path);
    }

    [Fact]
    public async Task CorruptedJson_ThrowsInvalidData()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, "{ invalid");
        await Assert.ThrowsAsync<InvalidDataException>(() => AppDataContext.CreateAsync(new JsonAppStateStore(path)));
        File.Delete(path);
    }

    [Fact]
    public async Task DuplicateVehicle_ThrowsInvalidData()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, """
        {
          "users": [],
          "vehicles": [
            { "type": "ElectricCar", "licensePlate":"AA", "model":"A", "classType":0, "x":0, "y":0, "isAvailable":true, "batteryPercentage":50, "maxRangeKm":100 },
            { "type": "ElectricCar", "licensePlate":"AA", "model":"B", "classType":0, "x":0, "y":0, "isAvailable":true, "batteryPercentage":60, "maxRangeKm":100 }
          ],
          "rentals": []
        }
        """);
        await Assert.ThrowsAsync<InvalidDataException>(() => AppDataContext.CreateAsync(new JsonAppStateStore(path)));
        File.Delete(path);
    }

    [Fact]
    public async Task SequentialOperations_ArePersisted()
    {
        var (path, context, service, pro) = await BuildFreshSystemAsync();
        var first = service.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        var serviceForReturn = CreateService(context, DateTime.UtcNow.AddHours(2));
        serviceForReturn.ReturnCar(first.Id, new Location(1, 1));
        var serviceAfterReturn = CreateService(context, DateTime.UtcNow.AddHours(3));
        var second = serviceAfterReturn.BookNearestCar(pro, CarClass.Economy, new Location(0, 0)).Value!;
        await context.SaveAsync();

        var reloaded = await AppDataContext.CreateAsync(new JsonAppStateStore(path));
        Assert.Equal(2, reloaded.Rentals.Count);
        Assert.Contains(reloaded.Rentals, r => r.Id == second.Id && r.Status == RentalStatus.Active);
        File.Delete(path);
    }

    [Fact]
    public async Task SaveWithRetry_InvalidPath_ThrowsAfterAttempts()
    {
        var badPath = Path.GetTempPath();
        var context = new AppDataContext(new AppState(), new JsonAppStateStore(badPath));
        await Assert.ThrowsAsync<IOException>(() => context.SaveWithRetryAsync(2));
    }

    [Fact]
    public async Task SaveWithRetry_EmitsTraceMessagesOnFailure()
    {
        var badPath = Path.GetTempPath();
        var traces = new List<string>();
        var context = new AppDataContext(new AppState(), new JsonAppStateStore(badPath));
        await Assert.ThrowsAsync<IOException>(() => context.SaveWithRetryAsync(2, traces.Add));
        Assert.NotEmpty(traces);
    }

    private static RentalService CreateService(AppDataContext context, DateTime now) =>
        new(new VehicleRepository(context), new RentalRepository(context), new UserRepository(context), new HourlyPricingStrategy(), new FixedClock { UtcNow = now });

    private static async Task<(string path, AppDataContext context, RentalService service, User pro)> BuildFreshSystemAsync()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        var context = await AppDataContext.CreateAsync(new JsonAppStateStore(path));
        var pro = context.Users.First(user => user.Name == "Профі");
        return (path, context, CreateService(context, DateTime.UtcNow), pro);
    }
}
