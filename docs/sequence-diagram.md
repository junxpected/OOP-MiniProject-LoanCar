```mermaid
sequenceDiagram
    autonumber
    actor U as Користувач
    participant UI as Console UI
    participant RS as RentalService
    participant VR as VehicleRepository
    participant RR as RentalRepository
    participant CTX as AppDataContext
    participant ST as JsonAppStateStore

    U->>UI: Обирає "Забронювати авто"
    UI->>RS: BookNearestCar(user, class, location)
    RS->>VR: GetAllAvailable(class)
    VR-->>RS: Available vehicles
    RS->>RR: Add(rental)
    RS-->>UI: Result.Success(rental)

    U->>UI: Обирає "Повернути авто"
    UI->>RS: ReturnCar(rentalId, returnLocation)
    RS->>RR: GetById(rentalId)
    RS->>RR: Update(rental)
    RS->>VR: Update(vehicle)
    RS-->>UI: Result.Success(price)

    U->>UI: Обирає "Зберегти стан"
    UI->>CTX: SaveAsync()
    CTX->>ST: SaveAsync(appState)
    ST-->>CTX: OK
    CTX-->>UI: OK
```
