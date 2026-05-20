# Syllabus Coverage Matrix

## Основи ООП
- **Використано:** класи, інкапсуляція, value object (`Location`), інваріанти.

## Абстракції, поліморфізм, інтерфейси
- **Використано:** `Vehicle` (abstract), `ElectricCar/CombustionCar`, репозиторні інтерфейси.

## Generics, колекції, LINQ, делегати
- **Використано:** `Result<T>`, `IDataStore<T>`, `Dictionary`, `HashSet`, LINQ-запити.
- **Частково:** делегат `Action<string>` для trace у retry.

## Обробка помилок і persistence
- **Використано:** `Result<T>`, `InvalidDataException`, `LoadAsync/SaveAsync`, retry для I/O.

## SOLID
- **Використано:** DIP через інтерфейси; SRP по шарах; OCP через Strategy.

## Патерни
- **Використано обов’язково:** Strategy (`IPricingStrategy`).
- **Розширення:** retry-стратегія збереження (спрощений resilience-підхід).

## UML
- **Використано:** class diagram і sequence diagram в `docs/`.

## Тестування
- **Використано:** xUnit, Theory, integration тести, Moq, coverage, CI gate.

## Рефакторинг
- **Використано:** виділення seams (`IClock`), локальні покращення читабельності перед релізом.
