# DEVELOPER_GUIDE

## Архітектура
- `Domain` — сутності (`User`, `Vehicle`, `Rental`) та інваріанти.
- `Application` — `AuthService`, `RentalService`, `IPricingStrategy`, `IClock`.
- `Infrastructure` — `JsonAppStateStore`, `AppDataContext`, репозиторії.
- `Console` — тільки UI, без дублювання бізнес-логіки.

## Розширення
- Новий тариф: створити клас, що реалізує `IPricingStrategy`.
- Нове сховище: реалізувати `IDataStore<T>` і підключити в `AppDataContext`.
- Нові запити: додати LINQ-метод у `RentalService` і пункт меню.

## Запуск розробки
- Запуск програми: `dotnet run --project src/LoanCar.Console`
- Тести: `dotnet test`
- Coverage:  
  `dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover /p:CoverletOutput=./TestResults/coverage/`

## Тестова стратегія
- Див. `docs/test-strategy.md` та `docs/test-matrix.md`.

## Правила коду
- Бізнес-правила — у сервісах/домені.
- Console шар не приймає рішень за домен.
- Зміни робити мінімальні, з фокусом на читабельність.
