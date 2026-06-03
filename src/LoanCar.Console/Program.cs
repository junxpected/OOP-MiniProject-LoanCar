using LoanCar.Application;
using LoanCar.Domain;
using LoanCar.Infrastructure;

namespace LoanCar.ConsoleApp;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        var store = new JsonAppStateStore();
        AppDataContext context;

        try
        {
            context = await AppDataContext.CreateAsync(store);
        }
        catch (InvalidDataException exception)
        {
            Console.WriteLine($"[ПОМИЛКА ЗАВАНТАЖЕННЯ] {exception.Message}");
            return;
        }

        if (args.Contains("--health", StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine("Healthy");
            return;
        }

        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            SaveStateOnShutdown(context);
            Environment.Exit(0);
        };

        AppDomain.CurrentDomain.ProcessExit += (_, _) => SaveStateOnShutdown(context);

        IUserRepository userRepository = new UserRepository(context);
        IVehicleRepository vehicleRepository = new VehicleRepository(context);
        IRentalRepository rentalRepository = new RentalRepository(context);
        IPricingStrategy pricingStrategy = new LongTermPricingStrategy();
        IClock clock = new SystemClock();

        var authService = new AuthService(userRepository);
        var rentalService = new RentalService(vehicleRepository, rentalRepository, userRepository, pricingStrategy, clock);

        Console.WriteLine("=== NextGen CarSharing ===");
        Console.WriteLine("Тестові акаунти: 'Новачок' або 'Профі'");
        Console.Write("Ім'я: ");

        var loginResult = authService.Login(Console.ReadLine() ?? string.Empty);
        if (!loginResult.IsSuccess)
        {
            Console.WriteLine($"[Помилка] {loginResult.ErrorMessage}");
            return;
        }

        var user = loginResult.Value!;
        Console.WriteLine($"Вітаємо, {user.Name}!");

        var running = true;
        while (running)
        {
            Console.WriteLine();
            Console.WriteLine("1. Забронювати авто");
            Console.WriteLine("2. Повернути авто");
            Console.WriteLine("3. Скасувати активну оренду");
            Console.WriteLine("4. Мої оренди");
            Console.WriteLine("5. Аналітика (LINQ)");
            Console.WriteLine("6. Зберегти стан");
            Console.WriteLine("0. Вихід");
            Console.Write("Вибір: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1":
                    BookCar(user, rentalService);
                    break;
                case "2":
                    ReturnCar(rentalService);
                    break;
                case "3":
                    CancelRental(rentalService);
                    break;
                case "4":
                    ShowUserRentals(rentalService, user);
                    break;
                case "5":
                    ShowAnalytics(rentalService);
                    break;
                case "6":
                    await SaveStateAsync(context);
                    break;
                case "0":
                    await SaveStateAsync(context);
                    running = false;
                    break;
                default:
                    Console.WriteLine("Невідома команда.");
                    break;
            }
        }
    }

    private static void SaveStateOnShutdown(AppDataContext context)
    {
        try
        {
            context.SaveWithRetryAsync(trace: message => Console.WriteLine($"[TRACE] {message}"))
                .GetAwaiter()
                .GetResult();
            Console.WriteLine("[OK] Стан збережено перед завершенням.");
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ПОМИЛКА ЗАВЕРШЕННЯ] {exception.Message}");
        }
    }

    private static void BookCar(User user, RentalService service)
    {
        var location = ReadLocation("координати користувача");
        Console.WriteLine("Клас: 0-Economy 1-Comfort 2-Premium 3-Cargo");
        Console.Write("Вибір: ");
        if (!int.TryParse(Console.ReadLine(), out var classCode) || classCode < 0 || classCode > 3)
        {
            Console.WriteLine("Некоректний клас авто.");
            return;
        }

        var result = service.BookNearestCar(user, (CarClass)classCode, location);
        if (!result.IsSuccess)
        {
            Console.WriteLine($"[ВІДМОВА] {result.ErrorMessage}");
            return;
        }

        var rental = result.Value!;
        Console.WriteLine($"[УСПІХ] Оренда {rental.Id}");
        Console.WriteLine($"Авто: {rental.Vehicle.Model} ({rental.Vehicle.LicensePlate})");
    }

    private static void ReturnCar(RentalService service)
    {
        var active = service.GetActiveRentals().ToList();
        if (active.Count == 0)
        {
            Console.WriteLine("Активних оренд немає.");
            return;
        }

        var rentalId = SelectRental(active);
        var location = ReadLocation("координати повернення");
        var result = service.ReturnCar(rentalId, location);
        Console.WriteLine(result.IsSuccess
            ? $"[УСПІХ] Оренду завершено. Вартість: {result.Value!.TotalPrice:C}"
            : $"[ПОМИЛКА] {result.ErrorMessage}");
    }

    private static void CancelRental(RentalService service)
    {
        var active = service.GetActiveRentals().ToList();
        if (active.Count == 0)
        {
            Console.WriteLine("Активних оренд немає.");
            return;
        }

        var rentalId = SelectRental(active);
        var result = service.CancelRental(rentalId);
        Console.WriteLine(result.IsSuccess ? "[УСПІХ] Оренду скасовано." : $"[ПОМИЛКА] {result.ErrorMessage}");
    }

    private static void ShowUserRentals(RentalService service, User user)
    {
        var history = service.GetUserHistory(user.Id);
        if (history.Count == 0)
        {
            Console.WriteLine("Історія оренд порожня.");
            return;
        }

        foreach (var rental in history)
            Console.WriteLine($"{rental.Id} | {rental.Vehicle.Model} | {rental.Status} | {rental.StartDate:g}");
    }

    private static void ShowAnalytics(RentalService service)
    {
        Console.WriteLine("Топ класів авто:");
        foreach (var item in service.GetTopCarClasses())
            Console.WriteLine($"{item.Class}: {item.Count}");

        Console.WriteLine("Дохід по класах:");
        foreach (var item in service.GetRevenueByClass())
            Console.WriteLine($"{item.Key}: {item.Value:C}");

        Console.WriteLine("Авто з низьким запасом ходу:");
        foreach (var vehicle in service.GetLowRangeVehicles())
            Console.WriteLine($"{vehicle.Model}: {vehicle.CalculateRemainingRangeKm():F1} км");

        var averageHours = service.GetActiveRentals().DefaultIfEmpty()
            .Average(rental => rental is null ? 0 : rental.GetDurationHours());
        Console.WriteLine($"Середня тривалість активної оренди: {averageHours:F1} год");
    }

    private static async Task SaveStateAsync(AppDataContext context)
    {
        try
        {
            await context.SaveWithRetryAsync(trace: message => Console.WriteLine($"[TRACE] {message}"));
            Console.WriteLine("[OK] Стан збережено.");
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ПОМИЛКА ЗБЕРЕЖЕННЯ] {exception.Message}");
        }
    }

    private static Guid SelectRental(IReadOnlyList<Rental> rentals)
    {
        for (var index = 0; index < rentals.Count; index++)
            Console.WriteLine($"{index + 1}. {rentals[index].Id} | {rentals[index].Vehicle.Model}");

        Console.Write("Номер оренди: ");
        if (!int.TryParse(Console.ReadLine(), out var selected) || selected < 1 || selected > rentals.Count)
            return rentals[0].Id;

        return rentals[selected - 1].Id;
    }

    private static Location ReadLocation(string prompt)
    {
        Console.Write($"Введіть X ({prompt}): ");
        var x = double.TryParse(Console.ReadLine(), out var xValue) ? xValue : 0;
        Console.Write($"Введіть Y ({prompt}): ");
        var y = double.TryParse(Console.ReadLine(), out var yValue) ? yValue : 0;
        return new Location(x, y);
    }
}
