using System;

namespace LoanCar.Domain
{
    public enum RentalStatus
    {
        Active,
        Completed,
        Cancelled
    }

    public class Rental
    {
        public Guid Id { get; }
        public User User { get; }
        public Vehicle Vehicle { get; }
        public Location StartLocation { get; }
        public DateTime StartDate { get; }
        public DateTime EndDate { get; private set; }
        public decimal TotalPrice { get; private set; }
        public RentalStatus Status { get; private set; }
        public static readonly int MaxRentalDays = 30;

        public Rental(
            User user,
            Vehicle vehicle,
            Location startLocation,
            DateTime startDate,
            Guid? id = null,
            RentalStatus status = RentalStatus.Active,
            DateTime? endDate = null,
            decimal totalPrice = 0m)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (vehicle == null) throw new ArgumentNullException(nameof(vehicle));
            if (startLocation == null) throw new ArgumentNullException(nameof(startLocation));

            Id = id ?? Guid.NewGuid();
            User = user;
            Vehicle = vehicle;
            StartLocation = startLocation;
            StartDate = startDate;
            Status = status;
            EndDate = endDate ?? default;
            TotalPrice = totalPrice;
        }

        public void Complete(DateTime endDate, decimal price)
        {
            if (Status != RentalStatus.Active)
                throw new InvalidOperationException("Можна завершити лише активну оренду.");
            if (endDate <= StartDate)
                throw new ArgumentException("Дата повернення має бути пізніше дати початку.");

            EndDate = endDate;
            TotalPrice = price;
            Status = RentalStatus.Completed;
        }

        public void Cancel()
        {
            if (Status != RentalStatus.Active)
                throw new InvalidOperationException("Можна скасувати лише активну оренду.");
            Status = RentalStatus.Cancelled;
        }

        public double GetDurationHours(DateTime? currentTime = null)
        {
            var end = Status == RentalStatus.Active ? (currentTime ?? DateTime.UtcNow) : EndDate;
            return (end - StartDate).TotalHours;
        }
    }
}
