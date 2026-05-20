# LoanCar

Міні-проєкт каршерінгу (OOP, Clean Architecture) з бізнес-правилами, JSON persistence, LINQ-запитами та тестами.

## Що реалізовано (Lab 35)
- 3 use cases: бронювання, повернення, скасування оренди.
- JSON збереження/відновлення стану (`LoadAsync/SaveAsync`).
- Strategy для ціноутворення (`IPricingStrategy`).
- Меню аналітики з LINQ-запитами та агрегованою статистикою.
- Розширене тестове покриття для домену, сервісів і persistence.

## Що додано в Lab 36
- Test strategy і test matrix (`docs/test-strategy.md`, `docs/test-matrix.md`).
- Quality refactoring для тестованості (`IClock`, контроль часу в сервісах).
- Fault handling для збереження: `SaveWithRetryAsync` з trace.
- 38 автотестів (unit + integration).
- Coverage + quality gate у CI (threshold line coverage 70%).

## Запуск
- `dotnet run --project src/LoanCar.Console`

## Тести
- `dotnet test`
- `dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover /p:CoverletOutput=./TestResults/coverage/`

## Документація
- `docs/vision.md`
- `docs/backlog.md`
- `docs/iteration-1.md`
- `docs/iteration-2-plan.md`
- `docs/iteration-2.md`
- `docs/test-strategy.md`
- `docs/test-matrix.md`
- `docs/iteration-3.md`
- `TESTING.md`
