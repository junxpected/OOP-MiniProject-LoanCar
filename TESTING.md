# TESTING

## Local run
- `dotnet test`
- З coverage:  
  `dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover /p:CoverletOutput=./TestResults/coverage/`

## Що покрито
- **Unit tests:** доменні інваріанти, межові значення, статусні переходи, pricing strategy, негативні сценарії.
- **Integration tests:** повний цикл `save -> reload -> business operation`, робота з відсутнім/пошкодженим файлом, послідовні операції, retry/fault handling.

## Негативні сценарії
- Пошкоджений JSON.
- Дублікати номерів авто.
- Повернення/скасування в некоректних станах.
- Невдале збереження з retry та трасуванням.
