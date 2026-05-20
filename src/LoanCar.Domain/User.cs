using System;

namespace LoanCar.Domain
{
    public class User
    {
        public Guid Id { get; }
        public string Name { get; }
        public int DrivingExperienceYears { get; }
        public bool HasActiveRental { get; private set; }

        public User(string name, int drivingExperienceYears, Guid? id = null, bool hasActiveRental = false)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Ім'я користувача не може бути порожнім.", nameof(name));
            if (drivingExperienceYears < 0)
                throw new ArgumentOutOfRangeException(nameof(drivingExperienceYears));

            Id = id ?? Guid.NewGuid();
            Name = name;
            DrivingExperienceYears = drivingExperienceYears;
            HasActiveRental = hasActiveRental;
        }

        // Бізнес-правило: чи можна орендувати преміум/вантажівку?
        public bool CanRentPremiumOrCargo()
        {
            return DrivingExperienceYears >= 2;
        }

        public void StartRental() => HasActiveRental = true;
        public void EndRental() => HasActiveRental = false;
    }
}
