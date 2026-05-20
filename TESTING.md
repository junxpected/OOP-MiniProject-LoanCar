# TESTING

## Local run
- `dotnet test`
- З coverage:  
  `dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover /p:CoverletOutput=./TestResults/coverage/`

## Поточні метрики
- Загальна кількість тестів: `38`.
- Unit tests: `30`.
- Integration tests: `8`.
- Coverage (line total): `89.31%`.

## Що покрито
- **Unit tests:** доменні інваріанти, межові значення, статусні переходи, pricing strategy, негативні сценарії.
- **Integration tests:** повний цикл `save -> reload -> business operation`, робота з відсутнім/пошкодженим файлом, послідовні операції, retry/fault handling.

## Негативні сценарії
- Пошкоджений JSON.
- Дублікати номерів авто.
- Повернення/скасування в некоректних станах.
- Невдале збереження з retry та трасуванням.

## CI quality gate
- Workflow: `.github/workflows/dotnet.yml`.
- Pipeline падає, якщо не проходять тести або line coverage нижче 70%.
