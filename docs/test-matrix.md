# Test Matrix (Lab 36)

| Use case / правило | Тип тесту | Приклади тестів |
|---|---|---|
| Бронювання найближчого авто | Unit + Integration | `Book_UsesNearestVehicle`, `SaveReload_AllowsFurtherBusinessOperations` |
| Заборона Premium/Cargo для новачка | Unit | `Book_NovicePremium_ReturnsFailure` |
| Ліміт однієї активної оренди | Unit | `Book_UserWithActiveRental_ReturnsFailure` |
| Повернення лише активної оренди | Unit | `Return_CompletedRental_ReturnsFailure` |
| Ліміт максимального строку оренди | Unit | `Return_TooLongRental_ReturnsFailure` |
| Скасування тільки 15 хвилин | Unit | `Cancel_After15Minutes_ReturnsFailure`, `Cancel_Within15Minutes_Succeeds` |
| Persistence full cycle | Integration | `SaveReload_PreservesUsersVehiclesRentals`, `SequentialOperations_ArePersisted` |
| Fault handling JSON/I-O | Integration | `CorruptedJson_ThrowsInvalidData`, `SaveWithRetry_InvalidPath_ThrowsAfterAttempts` |
