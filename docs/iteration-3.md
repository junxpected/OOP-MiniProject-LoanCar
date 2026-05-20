# Звіт по Ітерації 3 (Lab 36)

## Що зроблено
- Додано `docs/test-strategy.md` і формалізовано test pyramid.
- Проведено цільовий рефакторинг для тестованості: введено `IClock`, прибрано прямі залежності від `DateTime.UtcNow`.
- Розширено fault handling у persistence: `SaveWithRetryAsync` з трасуванням і чіткою відмовою.
- Додано unit + integration тести під критичні й негативні сценарії.
- Підключено coverage і quality gate в CI.

## Метрики
- Unit tests: **30**.
- Integration tests: **8**.
- Загалом: **38 тестів**.
- Coverage (line, total): **89.31%** (`dotnet test /p:CollectCoverage=true ...`).
- Quality gate: поріг **70% line coverage** у CI.

## Усунуті smells
- Time coupling (прямий `DateTime.UtcNow`) у сервісі.
- Слабко контрольовані помилки збереження (додано retry + trace).
- Нечітке розділення unit/integration фокусу (формалізовано в test strategy + matrix).

## Ризики перед Lab 37
- Консольний шар ще мінімально покритий (фокус був на бізнес- і persistence-рівні).
- Відсутня деградація для частково пошкодженого файлу (зараз fail-fast).
- Немає property-based/fuzz тестів для широких випадкових вхідних наборів.

## Що завершити на Lab 37
- Посилити адаптивність persistence (опційно XML/adapter).
- Додати додаткові non-functional checks (analyzers/perf smoke).
- Оформити релізні сценарії демонстрації та стабілізацію UX меню.
