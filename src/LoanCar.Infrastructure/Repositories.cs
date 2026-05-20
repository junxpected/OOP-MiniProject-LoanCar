using System.Text.Json;
using LoanCar.Application;
using LoanCar.Domain;

namespace LoanCar.Infrastructure;

public sealed class AppState
{
    public List<User> Users { get; init; } = [];
    public List<Vehicle> Vehicles { get; init; } = [];
    public List<Rental> Rentals { get; init; } = [];
}

internal sealed class AppStateDto
{
    public List<UserDto> Users { get; init; } = [];
    public List<VehicleDto> Vehicles { get; init; } = [];
    public List<RentalDto> Rentals { get; init; } = [];
}

internal sealed record UserDto(Guid Id, string Name, int DrivingExperienceYears, bool HasActiveRental);
internal sealed record VehicleDto(
    string Type,
    string LicensePlate,
    string Model,
    CarClass ClassType,
    double X,
    double Y,
    bool IsAvailable,
    int? BatteryPercentage,
    double? MaxRangeKm,
    double? CurrentFuelLiters,
    double? FuelConsumptionPer100Km);
internal sealed record RentalDto(
    Guid Id,
    Guid UserId,
    string VehicleLicensePlate,
    double StartX,
    double StartY,
    DateTime StartDate,
    DateTime? EndDate,
    decimal TotalPrice,
    RentalStatus Status);

public class JsonAppStateStore : IDataStore<AppState>
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public JsonAppStateStore(string filePath = "data/app-state.json")
    {
        _filePath = filePath;
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);
    }

    public async Task<AppState> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
            return new AppState();

        try
        {
            await using var stream = File.OpenRead(_filePath);
            var dto = await JsonSerializer.DeserializeAsync<AppStateDto>(stream, _jsonOptions, cancellationToken);
            if (dto is null)
                return new AppState();

            Validate(dto);
            return MapToDomain(dto);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Файл '{_filePath}' має пошкоджений JSON.", exception);
        }
    }

    public async Task SaveAsync(AppState data, CancellationToken cancellationToken = default)
    {
        var dto = MapToDto(data);
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, dto, _jsonOptions, cancellationToken);
    }

    private static void Validate(AppStateDto dto)
    {
        var userIds = new HashSet<Guid>();
        foreach (var user in dto.Users)
        {
            if (!userIds.Add(user.Id))
                throw new InvalidDataException($"Конфлікт даних: дубльований User.Id '{user.Id}'.");
        }

        var licensePlates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var vehicle in dto.Vehicles)
        {
            if (!licensePlates.Add(vehicle.LicensePlate))
                throw new InvalidDataException($"Конфлікт даних: дубльований номер авто '{vehicle.LicensePlate}'.");
        }
    }

    private static AppState MapToDomain(AppStateDto dto)
    {
        var users = dto.Users
            .Select(item => new User(item.Name, item.DrivingExperienceYears, item.Id, item.HasActiveRental))
            .ToDictionary(user => user.Id);

        var vehicles = dto.Vehicles
            .Select(ToVehicle)
            .ToDictionary(vehicle => vehicle.LicensePlate, StringComparer.OrdinalIgnoreCase);

        var rentals = dto.Rentals.Select(item =>
        {
            if (!users.TryGetValue(item.UserId, out var user))
                throw new InvalidDataException($"Конфлікт даних: User '{item.UserId}' для оренди '{item.Id}' не знайдено.");
            if (!vehicles.TryGetValue(item.VehicleLicensePlate, out var vehicle))
                throw new InvalidDataException($"Конфлікт даних: Vehicle '{item.VehicleLicensePlate}' для оренди '{item.Id}' не знайдено.");

            return new Rental(
                user,
                vehicle,
                new Location(item.StartX, item.StartY),
                item.StartDate,
                item.Id,
                item.Status,
                item.EndDate,
                item.TotalPrice);
        }).ToList();

        return new AppState
        {
            Users = users.Values.ToList(),
            Vehicles = vehicles.Values.ToList(),
            Rentals = rentals
        };
    }

    private static AppStateDto MapToDto(AppState state) =>
        new()
        {
            Users = state.Users
                .Select(user => new UserDto(user.Id, user.Name, user.DrivingExperienceYears, user.HasActiveRental))
                .ToList(),
            Vehicles = state.Vehicles
                .Select(vehicle => vehicle switch
                {
                    ElectricCar electric => new VehicleDto(
                        nameof(ElectricCar),
                        electric.LicensePlate,
                        electric.Model,
                        electric.ClassType,
                        electric.CurrentLocation.X,
                        electric.CurrentLocation.Y,
                        electric.IsAvailable,
                        electric.BatteryPercentage,
                        electric.MaxRangeKm,
                        null,
                        null),
                    CombustionCar combustion => new VehicleDto(
                        nameof(CombustionCar),
                        combustion.LicensePlate,
                        combustion.Model,
                        combustion.ClassType,
                        combustion.CurrentLocation.X,
                        combustion.CurrentLocation.Y,
                        combustion.IsAvailable,
                        null,
                        null,
                        combustion.CurrentFuelLiters,
                        combustion.FuelConsumptionPer100Km),
                    _ => throw new InvalidOperationException("Непідтримуваний тип авто.")
                })
                .ToList(),
            Rentals = state.Rentals
                .Select(rental => new RentalDto(
                    rental.Id,
                    rental.User.Id,
                    rental.Vehicle.LicensePlate,
                    rental.StartLocation.X,
                    rental.StartLocation.Y,
                    rental.StartDate,
                    rental.Status == RentalStatus.Active ? null : rental.EndDate,
                    rental.TotalPrice,
                    rental.Status))
                .ToList()
        };

    private static Vehicle ToVehicle(VehicleDto dto) =>
        dto.Type switch
        {
            nameof(ElectricCar) => new ElectricCar(
                dto.LicensePlate,
                dto.Model,
                dto.ClassType,
                new Location(dto.X, dto.Y),
                dto.BatteryPercentage ?? 0,
                dto.MaxRangeKm ?? 0,
                dto.IsAvailable),
            nameof(CombustionCar) => new CombustionCar(
                dto.LicensePlate,
                dto.Model,
                dto.ClassType,
                new Location(dto.X, dto.Y),
                dto.CurrentFuelLiters ?? 0,
                dto.FuelConsumptionPer100Km ?? 1,
                dto.IsAvailable),
            _ => throw new InvalidDataException($"Непідтримуваний тип авто '{dto.Type}'.")
        };
}

public sealed class AppDataContext
{
    private readonly JsonAppStateStore _store;
    public List<User> Users { get; }
    public List<Vehicle> Vehicles { get; }
    public List<Rental> Rentals { get; }

    public AppDataContext(AppState state, JsonAppStateStore store)
    {
        _store = store;
        Users = state.Users;
        Vehicles = state.Vehicles;
        Rentals = state.Rentals;
    }

    public Task SaveAsync(CancellationToken cancellationToken = default) =>
        _store.SaveAsync(new AppState { Users = Users, Vehicles = Vehicles, Rentals = Rentals }, cancellationToken);

    public async Task SaveWithRetryAsync(
        int maxAttempts = 3,
        Action<string>? trace = null,
        CancellationToken cancellationToken = default)
    {
        if (maxAttempts < 1)
            throw new ArgumentOutOfRangeException(nameof(maxAttempts));

        Exception? lastError = null;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await SaveAsync(cancellationToken);
                return;
            }
            catch (IOException error)
            {
                lastError = error;
                trace?.Invoke($"Save attempt {attempt}/{maxAttempts} failed: {error.Message}");
                if (attempt == maxAttempts) break;
                await Task.Delay(50, cancellationToken);
            }
            catch (UnauthorizedAccessException error)
            {
                lastError = error;
                trace?.Invoke($"Save attempt {attempt}/{maxAttempts} failed: {error.Message}");
                if (attempt == maxAttempts) break;
                await Task.Delay(50, cancellationToken);
            }
        }

        throw new IOException($"Не вдалося зберегти стан після {maxAttempts} спроб.", lastError);
    }

    public static async Task<AppDataContext> CreateAsync(JsonAppStateStore store, CancellationToken cancellationToken = default)
    {
        var loaded = await store.LoadAsync(cancellationToken);
        if (loaded.Users.Count == 0 && loaded.Vehicles.Count == 0)
            loaded = BuildSeedState();
        return new AppDataContext(loaded, store);
    }

    private static AppState BuildSeedState() =>
        new()
        {
            Users =
            [
                new User("Новачок", 1),
                new User("Профі", 5)
            ],
            Vehicles =
            [
                new ElectricCar("AA0001AA", "Nissan Leaf", CarClass.Economy, new Location(2, 3), 80, 200),
                new CombustionCar("BB0002BB", "Skoda Octavia", CarClass.Comfort, new Location(5, 5), 40, 7.5),
                new ElectricCar("CC0003CC", "Tesla Model S", CarClass.Premium, new Location(1, 1), 90, 500),
                new CombustionCar("DD0004DD", "Renault Master", CarClass.Cargo, new Location(10, 12), 60, 10.0)
            ],
            Rentals = []
        };
}

public class UserRepository : IUserRepository
{
    private readonly AppDataContext _context;
    public UserRepository(AppDataContext context) => _context = context;

    public User? GetById(Guid id) => _context.Users.FirstOrDefault(user => user.Id == id);
    public User? GetByName(string name) => _context.Users.FirstOrDefault(user => user.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    public IReadOnlyCollection<User> GetAll() => _context.Users.AsReadOnly();
    public void Add(User user) => _context.Users.Add(user);
    public void Update(User user) { }
}

public class VehicleRepository : IVehicleRepository
{
    private readonly AppDataContext _context;
    public VehicleRepository(AppDataContext context) => _context = context;

    public Vehicle? GetByLicensePlate(string licensePlate) =>
        _context.Vehicles.FirstOrDefault(vehicle => vehicle.LicensePlate.Equals(licensePlate, StringComparison.OrdinalIgnoreCase));
    public IReadOnlyCollection<Vehicle> GetAll() => _context.Vehicles.AsReadOnly();
    public IReadOnlyCollection<Vehicle> GetAllAvailable(CarClass desiredClass) =>
        _context.Vehicles.Where(vehicle => vehicle.IsAvailable && vehicle.ClassType == desiredClass).ToList();
    public void Add(Vehicle vehicle) => _context.Vehicles.Add(vehicle);
    public void Update(Vehicle vehicle) { }
}

public class RentalRepository : IRentalRepository
{
    private readonly AppDataContext _context;
    public RentalRepository(AppDataContext context) => _context = context;

    public Rental? GetById(Guid id) => _context.Rentals.FirstOrDefault(rental => rental.Id == id);
    public IReadOnlyCollection<Rental> GetAll() => _context.Rentals.AsReadOnly();
    public IReadOnlyCollection<Rental> GetByUser(Guid userId) => _context.Rentals.Where(rental => rental.User.Id == userId).ToList();
    public void Add(Rental rental) => _context.Rentals.Add(rental);
    public void Update(Rental rental) { }
}
