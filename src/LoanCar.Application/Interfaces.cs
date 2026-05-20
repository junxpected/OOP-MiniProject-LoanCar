using LoanCar.Domain;

namespace LoanCar.Application;

public interface IUserRepository
{
    User? GetById(Guid id);
    User? GetByName(string name);
    IReadOnlyCollection<User> GetAll();
    void Add(User user);
    void Update(User user);
}

public interface IVehicleRepository
{
    Vehicle? GetByLicensePlate(string licensePlate);
    IReadOnlyCollection<Vehicle> GetAll();
    IReadOnlyCollection<Vehicle> GetAllAvailable(CarClass desiredClass);
    void Add(Vehicle vehicle);
    void Update(Vehicle vehicle);
}

public interface IRentalRepository
{
    Rental? GetById(Guid id);
    IReadOnlyCollection<Rental> GetAll();
    IReadOnlyCollection<Rental> GetByUser(Guid userId);
    void Add(Rental rental);
    void Update(Rental rental);
}

public interface IDataStore<T>
{
    Task<T> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(T data, CancellationToken cancellationToken = default);
}
