# LoanCar

![CI](https://github.com/junxpected/OOP-MiniProject-LoanCar/actions/workflows/dotnet.yml/badge.svg)

Навчальний міні-проєкт з ООП: консольна система каршерінгу з бізнес-правилами, persistence, тестами та quality gate.

## Функціональність
- Бронювання найближчого авто з правилами допуску.
- Повернення авто з розрахунком ціни (Strategy).
- Скасування оренди в дозволене вікно часу.
- Збереження/відновлення стану через JSON.
- Аналітика на LINQ-запитах.

## Швидкий старт
- Запуск: `dotnet run --project src/LoanCar.Console`
- Тести: `dotnet test`
- Тести + coverage:  
  `dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover /p:CoverletOutput=./TestResults/coverage/`

## Структура
- `src/LoanCar.Domain` — сутності та інваріанти.
- `src/LoanCar.Application` — сервіси, use cases, стратегії.
- `src/LoanCar.Infrastructure` — JSON persistence та репозиторії.
- `src/LoanCar.Console` — консольний UI.
- `tests/LoanCar.Tests` — unit/integration тести.

## Документація
- `USER_GUIDE.md`
- `DEVELOPER_GUIDE.md`
- `TESTING.md`
- `CHANGELOG.md`
- `FINAL_REPORT.md`
- `DEMO.md`
- `PRESENTATION.md`
- `docs/release-plan.md`
- `docs/syllabus-coverage.md`
- `docs/defense-qa.md`
- `docs/iteration-4.md`
