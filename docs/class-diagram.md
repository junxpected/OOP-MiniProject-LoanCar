```mermaid
classDiagram
    class User
    class Vehicle
    class Rental
    class Location
    class AuthService
    class RentalService
    class IPricingStrategy
    class HourlyPricingStrategy
    class LongTermPricingStrategy
    class IUserRepository
    class IVehicleRepository
    class IRentalRepository
    class IDataStore~T~
    class JsonAppStateStore
    class AppDataContext
    class UserRepository
    class VehicleRepository
    class RentalRepository

    HourlyPricingStrategy ..|> IPricingStrategy
    LongTermPricingStrategy ..|> IPricingStrategy
    RentalService --> IPricingStrategy
    RentalService --> IUserRepository
    RentalService --> IVehicleRepository
    RentalService --> IRentalRepository
    AuthService --> IUserRepository

    JsonAppStateStore ..|> IDataStore~T~
    AppDataContext --> JsonAppStateStore
    UserRepository ..|> IUserRepository
    VehicleRepository ..|> IVehicleRepository
    RentalRepository ..|> IRentalRepository
    UserRepository --> AppDataContext
    VehicleRepository --> AppDataContext
    RentalRepository --> AppDataContext

    Rental --> User
    Rental --> Vehicle
    Vehicle --> Location
```
