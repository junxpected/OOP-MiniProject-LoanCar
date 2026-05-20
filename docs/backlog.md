# Backlog проєкту (План ітерацій)

## Ітерація 1 (Lab 34) - Baseline (Базовий функціонал)
- [done] Створення UML-діаграм (Class Diagram, Sequence Diagram).
- [done] Написання документації (Vision, Backlog).
- [done] Створення структури Solution (Domain, Application, Infrastructure, Console).
- [done] Розробка доменних моделей: `User` (зі стажем), абстрактний `Vehicle`, `ElectricCar`, `CombustionCar`.
- [done] Реалізація In-Memory репозиторіїв для користувачів та авто.
- [done] Створення `AuthService` (для симуляції логіну) та `RentalService` (перевірка стажу, розрахунок відстані).
- [done] Створення консольного меню для проходження головного сценарію від логіну до бронювання.

## Ітерація 2 (Lab 35) - Збереження даних та складні запити
- [done] Заміна In-Memory на JSON persistence (`JsonAppStateStore`, `AppDataContext`) з `LoadAsync/SaveAsync`.
- [done] Відновлення стану на старті та обробка помилок: відсутній файл, пошкоджений JSON, конфлікти даних.
- [done] Розширення use cases: бронювання, повернення, скасування оренди.
- [done] Впровадження Strategy для ціноутворення (`IPricingStrategy` + `LongTermPricingStrategy`).
- [done] LINQ-запити: активні оренди, історія користувача, топ класів, дохід по класах, low-range авто.
- [done] Розширене меню з операціями збереження/відновлення та аналітики.
- [done] Розширені unit-тести під бізнес-правила та persistence.

## Ітерація 3 (Lab 36) - Тестування та надійність
- [done] Сформовано `docs/test-strategy.md` і тестову матрицю.
- [done] Виконано рефакторинг для тестованості (`IClock`, seams для часу).
- [done] Додано 20+ unit-тестів критичної логіки та негативних сценаріїв.
- [done] Додано 8+ integration-тестів циклу persistence і fault handling.
- [done] Підключено coverage + quality gate у CI.
- [done] Додано `TESTING.md` і `docs/iteration-3.md`.

## Ітерація 4 (Lab 37) - Реліз та розширення
- [done] Фінальний release plan і scope (`docs/release-plan.md`).
- [done] Фінальний цільовий рефакторинг перед релізом (читабельність + XML comments).
- [done] Повний пакет документації (`README`, `USER_GUIDE`, `DEVELOPER_GUIDE`, `TESTING`, `CHANGELOG`, `FINAL_REPORT`).
- [done] Підготовлено демонстраційний пакет (`DEMO`, `PRESENTATION`, `docs/defense-qa.md`).
- [done] Підготовлено матрицю покриття курсу (`docs/syllabus-coverage.md`).
- [done] Репозиторій підготовлено до релізу `v1.0.0`.
