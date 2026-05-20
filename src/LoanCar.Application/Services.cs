using LoanCar.Domain;

namespace LoanCar.Application;

public class AuthService
{
    private readonly IUserRepository _userRepository;

    public AuthService(IUserRepository userRepository) => _userRepository = userRepository;

    /// Авторизує користувача за іменем.
    public Result<User> Login(string username)
    {
        var user = _userRepository.GetByName(username);
        return user is null
            ? Result<User>.Failure($"Користувача '{username}' не знайдено.")
            : Result<User>.Success(user);
    }
}

public class RentalService
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IRentalRepository _rentalRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPricingStrategy _pricingStrategy;
    private readonly IClock _clock;

    public RentalService(
        IVehicleRepository vehicleRepository,
        IRentalRepository rentalRepository,
        IUserRepository userRepository,
        IPricingStrategy pricingStrategy,
        IClock? clock = null)
    {
        _vehicleRepository = vehicleRepository;
        _rentalRepository = rentalRepository;
        _userRepository = userRepository;
        _pricingStrategy = pricingStrategy;
        _clock = clock ?? new SystemClock();
    }

    /// Бронює найближче доступне авто обраного класу.
    public Result<Rental> BookNearestCar(User user, CarClass desiredClass, Location userLocation)
    {
        if ((desiredClass == CarClass.Premium || desiredClass == CarClass.Cargo) && !user.CanRentPremiumOrCargo())
            return Result<Rental>.Failure("Для Premium/Cargo потрібен стаж від 2 років.");

        if (user.HasActiveRental)
            return Result<Rental>.Failure("Ви вже маєте активну оренду.");

        var nearest = _vehicleRepository
            .GetAllAvailable(desiredClass)
            .OrderBy(v => v.CurrentLocation.CalculateDistanceTo(userLocation))
            .FirstOrDefault();

        if (nearest is null)
            return Result<Rental>.Failure("Немає доступних авто обраного класу.");

        nearest.Book();
        user.StartRental();
        _vehicleRepository.Update(nearest);
        _userRepository.Update(user);

        var rental = new Rental(user, nearest, userLocation, _clock.UtcNow);
        _rentalRepository.Add(rental);
        return Result<Rental>.Success(rental);
    }

    /// Завершує активну оренду та рахує вартість.
    public Result<Rental> ReturnCar(Guid rentalId, Location returnLocation)
    {
        var rental = _rentalRepository.GetById(rentalId);
        if (rental is null)
            return Result<Rental>.Failure("Оренду не знайдено.");
        if (rental.Status != RentalStatus.Active)
            return Result<Rental>.Failure("Повернути можна лише активну оренду.");
        if (rental.GetDurationHours(_clock.UtcNow) > Rental.MaxRentalDays * 24)
            return Result<Rental>.Failure($"Оренда перевищила максимально дозволений термін ({Rental.MaxRentalDays} днів).");

        var endDate = _clock.UtcNow;
        var hours = Math.Ceiling((endDate - rental.StartDate).TotalHours);
        var price = _pricingStrategy.Calculate(rental.Vehicle, hours);

        rental.Complete(endDate, price);
        rental.Vehicle.CompleteRental(returnLocation);
        rental.User.EndRental();

        _rentalRepository.Update(rental);
        _vehicleRepository.Update(rental.Vehicle);
        _userRepository.Update(rental.User);

        return Result<Rental>.Success(rental);
    }

    /// Скасовує оренду, якщо вона ще активна і не прострочено вікно скасування.
    public Result<Rental> CancelRental(Guid rentalId)
    {
        var rental = _rentalRepository.GetById(rentalId);
        if (rental is null)
            return Result<Rental>.Failure("Оренду не знайдено.");
        if (rental.Status != RentalStatus.Active)
            return Result<Rental>.Failure("Скасувати можна лише активну оренду.");
        if ((_clock.UtcNow - rental.StartDate).TotalMinutes > 15)
            return Result<Rental>.Failure("Скасування можливе лише протягом 15 хвилин після бронювання.");

        rental.Cancel();
        rental.Vehicle.CompleteRental(rental.Vehicle.CurrentLocation);
        rental.User.EndRental();

        _rentalRepository.Update(rental);
        _vehicleRepository.Update(rental.Vehicle);
        _userRepository.Update(rental.User);

        return Result<Rental>.Success(rental);
    }

    public IReadOnlyCollection<Rental> GetActiveRentals() =>
        _rentalRepository.GetAll().Where(r => r.Status == RentalStatus.Active).ToList();

    public IReadOnlyCollection<Rental> GetUserHistory(Guid userId) =>
        _rentalRepository.GetByUser(userId).OrderByDescending(r => r.StartDate).ToList();

    public IReadOnlyCollection<(CarClass Class, int Count)> GetTopCarClasses(int top = 3) =>
        _rentalRepository.GetAll()
            .GroupBy(r => r.Vehicle.ClassType)
            .Select(group => (group.Key, group.Count()))
            .OrderByDescending(item => item.Item2)
            .Take(top)
            .Select(item => (Class: item.Key, Count: item.Item2))
            .ToList();

    public IReadOnlyDictionary<CarClass, decimal> GetRevenueByClass() =>
        _rentalRepository.GetAll()
            .Where(r => r.Status == RentalStatus.Completed)
            .GroupBy(r => r.Vehicle.ClassType)
            .ToDictionary(group => group.Key, group => group.Sum(r => r.TotalPrice));

    public IReadOnlyCollection<Vehicle> GetLowRangeVehicles(double thresholdKm = 50) =>
        _vehicleRepository.GetAll()
            .Where(vehicle => vehicle.CalculateRemainingRangeKm() < thresholdKm)
            .OrderBy(vehicle => vehicle.CalculateRemainingRangeKm())
            .ToList();
}
