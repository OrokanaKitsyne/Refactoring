using System;
using System.Collections.Generic;
using System.Linq;

namespace RefactoredSubscriptions
{
    internal static class Program
    {
        private static void Main()
        {
            ISubscriptionRepository repository = new InMemorySubscriptionRepository();
            SubscriptionService service = new SubscriptionService(repository);

            while (true)
            {
                PrintMenu();

                string command = ReadRequired("Введите команду: ");

                try
                {
                    if (command == "1")
                    {
                        CreateSubscription(service);
                    }
                    else if (command == "2")
                    {
                        CancelSubscription(service);
                    }
                    else if (command == "3")
                    {
                        ListActiveSubscriptions(service);
                    }
                    else if (command == "4")
                    {
                        return;
                    }
                    else
                    {
                        Console.WriteLine("Неизвестная команда.");
                    }
                }
                catch (DomainException ex)
                {
                    Console.WriteLine($"Ошибка: {ex.Message}");
                }
            }
        }

        private static void PrintMenu()
        {
            Console.WriteLine();
            Console.WriteLine("1 - Создать подписку");
            Console.WriteLine("2 - Отменить подписку");
            Console.WriteLine("3 - Показать активные подписки пользователя");
            Console.WriteLine("4 - Выход");
        }

        private static void CreateSubscription(SubscriptionService service)
        {
            SubscriptionId subscriptionId = new SubscriptionId(ReadRequired("Введите идентификатор подписки: "));
            UserId userId = new UserId(ReadRequired("Введите идентификатор пользователя: "));
            SubscriptionType type = SubscriptionTypeParser.Parse(ReadRequired("Введите тип (Basic/Premium): "));

            service.Create(subscriptionId, userId, type);

            Console.WriteLine("Подписка успешно создана.");
        }

        private static void CancelSubscription(SubscriptionService service)
        {
            SubscriptionId subscriptionId = new SubscriptionId(ReadRequired("Введите идентификатор подписки: "));

            service.Cancel(subscriptionId);

            Console.WriteLine("Подписка успешно отменена.");
        }

        private static void ListActiveSubscriptions(SubscriptionService service)
        {
            UserId userId = new UserId(ReadRequired("Введите идентификатор пользователя: "));

            IReadOnlyList<Subscription> activeSubscriptions = service.GetActiveByUser(userId);

            if (activeSubscriptions.Count == 0)
            {
                Console.WriteLine("Активные подписки отсутствуют.");
                return;
            }

            foreach (Subscription subscription in activeSubscriptions)
            {
                Console.WriteLine(subscription.ToDisplayString());
            }
        }

        private static string ReadRequired(string prompt)
        {
            Console.Write(prompt);
            string? value = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ValidationException("Значение не может быть пустым.");
            }

            return value.Trim();
        }
    }

    internal sealed class SubscriptionService
    {
        private readonly ISubscriptionRepository _repository;

        public SubscriptionService(ISubscriptionRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public void Create(SubscriptionId subscriptionId, UserId userId, SubscriptionType type)
        {
            EnsureNotExists(subscriptionId);

            DateOnly startDate = DateOnly.FromDateTime(DateTime.UtcNow);
            DateOnly endDate = startDate.AddMonths(1);

            Subscription subscription = Subscription.CreateActive(subscriptionId, userId, type, startDate, endDate);

            _repository.Add(subscription);
        }

        public void Cancel(SubscriptionId subscriptionId)
        {
            Subscription subscription = _repository.GetById(subscriptionId);

            subscription.Cancel();

            _repository.Update(subscription);
        }

        public IReadOnlyList<Subscription> GetActiveByUser(UserId userId)
        {
            return _repository
                .GetByUser(userId)
                .Where(s => s.Status == SubscriptionStatus.Active)
                .ToList();
        }

        private void EnsureNotExists(SubscriptionId subscriptionId)
        {
            bool exists = _repository.Exists(subscriptionId);

            if (exists)
            {
                throw new ValidationException($"Подписка '{subscriptionId.Value}' уже существует.");
            }
        }
    }

    internal interface ISubscriptionRepository
    {
        void Add(Subscription subscription);
        void Update(Subscription subscription);
        Subscription GetById(SubscriptionId subscriptionId);
        IReadOnlyList<Subscription> GetByUser(UserId userId);
        bool Exists(SubscriptionId subscriptionId);
    }

    internal sealed class InMemorySubscriptionRepository : ISubscriptionRepository
    {
        private readonly Dictionary<string, Subscription> _storage = new Dictionary<string, Subscription>();

        public void Add(Subscription subscription)
        {
            _storage.Add(subscription.Id.Value, subscription);
        }

        public void Update(Subscription subscription)
        {
            _storage[subscription.Id.Value] = subscription;
        }

        public Subscription GetById(SubscriptionId subscriptionId)
        {
            bool found = _storage.TryGetValue(subscriptionId.Value, out Subscription? subscription);

            if (!found || subscription is null)
            {
                throw new EntityNotFoundException($"Подписка '{subscriptionId.Value}' не найдена.");
            }

            return subscription;
        }

        public IReadOnlyList<Subscription> GetByUser(UserId userId)
        {
            return _storage.Values.Where(s => s.UserId.Value == userId.Value).ToList();
        }

        public bool Exists(SubscriptionId subscriptionId)
        {
            return _storage.ContainsKey(subscriptionId.Value);
        }
    }

    internal sealed class Subscription
    {
        public SubscriptionId Id { get; private set; }
        public UserId UserId { get; private set; }
        public SubscriptionType Type { get; private set; }
        public SubscriptionStatus Status { get; private set; }
        public DateOnly StartDate { get; private set; }
        public DateOnly EndDate { get; private set; }

        private Subscription(
            SubscriptionId id,
            UserId userId,
            SubscriptionType type,
            SubscriptionStatus status,
            DateOnly startDate,
            DateOnly endDate)
        {
            Id = id;
            UserId = userId;
            Type = type;
            Status = status;
            StartDate = startDate;
            EndDate = endDate;
        }

        public static Subscription CreateActive(
            SubscriptionId id,
            UserId userId,
            SubscriptionType type,
            DateOnly startDate,
            DateOnly endDate)
        {
            if (endDate <= startDate)
            {
                throw new ValidationException("Дата окончания должна быть позже даты начала.");
            }

            return new Subscription(id, userId, type, SubscriptionStatus.Active, startDate, endDate);
        }

        public void Cancel()
        {
            if (Status == SubscriptionStatus.Canceled)
            {
                throw new ValidationException("Подписка уже отменена.");
            }

            Status = SubscriptionStatus.Canceled;
        }

        public string ToDisplayString()
        {
            return $"{Id.Value} | {UserId.Value} | {Type} | {Status} | {StartDate:yyyy-MM-dd} - {EndDate:yyyy-MM-dd}";
        }
    }

    internal readonly struct SubscriptionId
    {
        public string Value { get; }

        public SubscriptionId(string value)
        {
            Value = value?.Trim() ?? string.Empty;

            if (Value.Length < 3)
            {
                throw new ValidationException("Идентификатор подписки должен содержать не менее 3 символов.");
            }
        }
    }

    internal readonly struct UserId
    {
        public string Value { get; }

        public UserId(string value)
        {
            Value = value?.Trim() ?? string.Empty;

            if (Value.Length < 3)
            {
                throw new ValidationException("Идентификатор пользователя должен содержать не менее 3 символов.");
            }
        }
    }

    internal enum SubscriptionType
    {
        Basic = 1,
        Premium = 2
    }

    internal static class SubscriptionTypeParser
    {
        public static SubscriptionType Parse(string value)
        {
            if (string.Equals(value, "Basic", StringComparison.OrdinalIgnoreCase))
            {
                return SubscriptionType.Basic;
            }

            if (string.Equals(value, "Premium", StringComparison.OrdinalIgnoreCase))
            {
                return SubscriptionType.Premium;
            }

            throw new ValidationException("Неизвестный тип подписки. Используйте Basic или Premium.");
        }
    }

    internal enum SubscriptionStatus
    {
        Active = 1,
        Canceled = 2
    }

    internal abstract class DomainException : Exception
    {
        protected DomainException(string message) : base(message)
        {
        }
    }

    internal sealed class ValidationException : DomainException
    {
        public ValidationException(string message) : base(message)
        {
        }
    }

    internal sealed class EntityNotFoundException : DomainException
    {
        public EntityNotFoundException(string message) : base(message)
        {
        }
    }
}