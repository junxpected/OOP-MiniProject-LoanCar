# Docker: контейнеризація LoanCar

## Перевірка Docker

```powershell
docker --version
docker run hello-world
docker info
```

Фактичний результат перевірки:

- `docker --version`: Docker version 29.5.2, build 79eb04c;
- `docker run hello-world`: контейнер успішно запустився і вивів `Hello from Docker!`;
- `docker info`: Docker Desktop, Server Version 29.5.2, WSL2 backend, architecture `x86_64`.

## Побудова образу

Проєкт використовує multi-stage build:

- `mcr.microsoft.com/dotnet/sdk:9.0` - етап відновлення залежностей і публікації;
- `mcr.microsoft.com/dotnet/runtime:9.0` - мінімальний runtime-етап для запуску;
- `.csproj` копіюються окремо перед `dotnet restore`, щоб Docker кешував NuGet-залежності.

```powershell
docker build -t myapp:v1 .
```

## Запуск контейнера

Без збереження стану між запусками:

```powershell
docker run --rm -it myapp:v1
```

Із volume mapping для файлового I/O:

```powershell
docker run --rm -it -v ${PWD}/data:/app/data myapp:v1
```

У Linux/macOS замість `${PWD}` можна використати `$(pwd)`:

```bash
docker run --rm -it -v $(pwd)/data:/app/data myapp:v1
```

Застосунок читає та записує стан у `/app/data/app-state.json`. У контейнері це відповідає локальній директорії `./data`.

## Docker Compose

```powershell
docker compose up --build
docker compose down
```

`docker-compose.yml` монтує `./data:/app/data` і встановлює `DOTNET_ENVIRONMENT=Production`.

## Перевірка роботи

1. Запустити контейнер з `-it`.
2. Увійти тестовим користувачем `Новачок` або `Профі`.
3. Виконати бронювання, повернення або перегляд аналітики.
4. Обрати пункт `6` або `0`, щоб зберегти стан.
5. Перевірити, що файл `data/app-state.json` оновився на хості.

Health check запускає команду:

```powershell
dotnet LoanCar.Console.dll --health
```

Якщо файл стану читається коректно, команда повертає `Healthy` і код `0`.

## Розмір образів та оптимізація

Команда для перегляду розміру:

```powershell
docker images myapp
```

Фактичний результат для `myapp:v1`:

| Image | Disk usage | Content size |
| --- | ---: | ---: |
| `myapp:v1` | 293 MB | 81.6 MB |

Очікуване порівняння:

| Підхід | Базовий образ | Очікуваний розмір |
| --- | --- | --- |
| Single-stage | `sdk:9.0` | ~900 MB |
| Multi-stage | `runtime:9.0` | ~200 MB |
| Multi-stage Alpine | `runtime:9.0-alpine` | ~100 MB |

Поточний Dockerfile використовує multi-stage build з `runtime:9.0`, тому фінальний образ не містить SDK, NuGet cache, вихідний код і тестові проєкти. Додатково `.dockerignore` виключає `bin/`, `obj/`, `.git/`, `tests/` та службові файли, що зменшує build context.

## Graceful shutdown

У `Program.cs` додано обробку `Console.CancelKeyPress` і `AppDomain.CurrentDomain.ProcessExit`. Перед зупинкою контейнера застосунок намагається зберегти поточний стан у `data/app-state.json`.
