using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DeliveryServiceApp
{
    // --- Інтерфейси ---
    public interface IPaymentMethod
    {
        string Name { get; }
        void Pay(decimal amount);
    }

    public interface ITransport
    {
        string Name { get; }
        double MaxWeight { get; }
        bool IsBusy { get; set; }
        bool CanTake(Order order);
        decimal CalculateCost(Order order);
    }

    // --- Способи оплати ---
    public class CardPayment : IPaymentMethod
    {
        public string Name => "Банківська картка";
        public void Pay(decimal amount) => Console.WriteLine($"[Оплата] Списано {amount:F2} грн з картки.");
    }

    public class CashPayment : IPaymentMethod
    {
        public string Name => "Готівка";
        public void Pay(decimal amount) => Console.WriteLine($"[Оплата] Отримано {amount:F2} грн готівкою.");
    }

    // --- Базовий абстрактний клас транспорту та його спадкоємці ---
    public abstract class Transport : ITransport
    {
        public string Name { get; }
        public double MaxWeight { get; }
        public bool IsBusy { get; set; }

        protected Transport(string name, double maxWeight)
        {
            Name = name;
            MaxWeight = maxWeight;
            IsBusy = false;
        }

        // Віртуальний метод CanTake(Order) за умовою
        public virtual bool CanTake(Order order) => order.Weight <= MaxWeight;

        // Абстрактний метод CalculateCost(Order) за умовою
        public abstract decimal CalculateCost(Order order);
    }

    // Клас Bike, який єдиний перевизначає CanTake(Order)
    public class Bike : Transport
    {
        private const double MaxDistance = 10.0;

        public Bike(double maxWeight) : base("Велосипед", maxWeight) { }

        public override bool CanTake(Order order) => base.CanTake(order) && order.Distance <= MaxDistance;

        public override decimal CalculateCost(Order order) => 20m + 5m * (decimal)order.Distance;
    }

    public class Car : Transport
    {
        public Car(double maxWeight) : base("Автомобіль", maxWeight) { }

        public override decimal CalculateCost(Order order) => 50m + 8m * (decimal)order.Distance + 1m * (decimal)order.Weight;
    }

    public class Truck : Transport
    {
        public Truck(double maxWeight) : base("Вантажівка", maxWeight) { }

        public override decimal CalculateCost(Order order) => 200m + 15m * (decimal)order.Distance + 0.5m * (decimal)order.Weight;
    }

    // --- Клас Замовлення ---
    public class Order
    {
        public int Number { get; }
        public string Description { get; }
        public double Weight { get; }
        public double Distance { get; }
        public ITransport AssignedTransport { get; set; }
        public decimal DeliveryCost { get; set; }
        public string PaymentMethodName { get; set; }

        public Order(int number, string description, double weight, double distance)
        {
            Number = number;
            Description = description;
            Weight = weight;
            Distance = distance;
        }

        public override string ToString()
        {
            string transportInfo = AssignedTransport != null
                ? $"{AssignedTransport.Name} ({DeliveryCost:F2} грн)"
                : "не призначено";
            string paymentInfo = !string.IsNullOrEmpty(PaymentMethodName)
                ? $", оплата: {PaymentMethodName}"
                : "";

            return $"Замовлення #{Number} \"{Description}\" ({Weight} кг, {Distance} км) | Транспорт: {transportInfo}{paymentInfo}";
        }
    }

    // --- Клас логіки служби доставки ---
    public class DeliveryService
    {
        private readonly List<ITransport> _transports = new List<ITransport>();
        private readonly List<Order> _activeOrders = new List<Order>();
        private readonly List<Order> _deliveryHistory = new List<Order>();

        public void AddTransport(ITransport transport)
        {
            _transports.Add(transport);
            Console.WriteLine($"[+] Додано транспорт: {transport.Name} (макс. вага: {transport.MaxWeight} кг)");
        }

        public void CreateOrder(Order order)
        {
            _activeOrders.Add(order);
            Console.WriteLine($"[+] Створено замовлення: #{order.Number} \"{order.Description}\" ({order.Weight} кг, {order.Distance} км)");
        }

        public void ShowAvailableCosts(Order order)
        {
            Console.WriteLine($"\n--- Вартість доставки для замовлення #{order.Number} ({order.Weight} кг, {order.Distance} км) ---");
            var suitable = _transports.Where(t => t.CanTake(order)).ToList();

            if (!suitable.Any())
            {
                Console.WriteLine(" Немає транспорту, який може виконати це замовлення.");
                return;
            }

            foreach (var transport in suitable)
            {
                string status = transport.IsBusy ? "зайнятий" : "вільний";
                Console.WriteLine($" • {transport.Name} ({status}): {transport.CalculateCost(order):F2} грн");
            }
        }

        public void AssignOrder(Order order, ITransport transport)
        {
            Console.WriteLine($"\n[Призначення] Замовлення #{order.Number} -> {transport.Name}:");

            if (!_activeOrders.Contains(order))
            {
                Console.WriteLine(" Помилка: замовлення не знайдено серед активних.");
                return;
            }
            if (order.AssignedTransport != null)
            {
                Console.WriteLine(" Помилка: замовленню вже призначено транспорт.");
                return;
            }
            if (transport.IsBusy)
            {
                Console.WriteLine(" Відмова: транспорт зараз зайнятий.");
                return;
            }
            if (!transport.CanTake(order))
            {
                Console.WriteLine(" Відмова: транспорт не підходить за вагою або відстанню.");
                return;
            }

            transport.IsBusy = true;
            order.AssignedTransport = transport;
            order.DeliveryCost = transport.CalculateCost(order);

            Console.WriteLine($" Успіх! Вартість: {order.DeliveryCost:F2} грн. {transport.Name} тепер зайнятий.");
        }

        public void DeliverOrder(Order order, IPaymentMethod paymentMethod)
        {
            Console.WriteLine($"\n[Доставка] Замовлення #{order.Number}:");

            if (!_activeOrders.Contains(order) || order.AssignedTransport == null)
            {
                Console.WriteLine(" Помилка: замовлення не активне або не має призначеного транспорту.");
                return;
            }

            paymentMethod.Pay(order.DeliveryCost);
            order.PaymentMethodName = paymentMethod.Name;

            order.AssignedTransport.IsBusy = false;
            _activeOrders.Remove(order);
            _deliveryHistory.Add(order);

            Console.WriteLine($" Успіх! Замовлення доставлено та перенесено в історію. {order.AssignedTransport.Name} знову вільний.");
        }

        public void PrintReport()
        {
            Console.WriteLine("\n================ ЗВІТ СЛУЖБИ ДОСТАВКИ ================");
            Console.WriteLine("Активні замовлення:");
            if (!_activeOrders.Any()) Console.WriteLine(" (немає)");
            foreach (var order in _activeOrders) Console.WriteLine($" - {order}");

            Console.WriteLine("\nІсторія доставок:");
            if (!_deliveryHistory.Any()) Console.WriteLine(" (немає)");
            foreach (var order in _deliveryHistory) Console.WriteLine($" - {order}");
            Console.WriteLine("======================================================\n");
        }
    }

    // --- Точка входу ---
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            DeliveryService deliveryService = new DeliveryService();

            // 1. Створення транспорту та замовлень
            ITransport bike = new Bike(maxWeight: 15);
            ITransport car = new Car(maxWeight: 300);
            ITransport truck = new Truck(maxWeight: 2000);

            deliveryService.AddTransport(bike);
            deliveryService.AddTransport(car);
            deliveryService.AddTransport(truck);

            Order order1 = new Order(1, "Документи", weight: 2, distance: 5);       // Підходить усім
            Order order2 = new Order(2, "Телевізор", weight: 25, distance: 12);     // Авто або вантажівка
            Order order3 = new Order(3, "Цемент", weight: 1000, distance: 20);      // Тільки вантажівка
            Order order4 = new Order(4, "Обід", weight: 1.5, distance: 3);          // Для перевірки зайнятості велосипеда
            Order order5 = new Order(5, "Екскаватор", weight: 4500, distance: 15);  // Заважке для всіх

            deliveryService.CreateOrder(order1);
            deliveryService.CreateOrder(order2);
            deliveryService.CreateOrder(order3);
            deliveryService.CreateOrder(order4);
            deliveryService.CreateOrder(order5);

            // 2. Показати вартість доставки кожним доступним транспортом
            deliveryService.ShowAvailableCosts(order1);
            deliveryService.ShowAvailableCosts(order2);
            deliveryService.ShowAvailableCosts(order5);

            // 3. Призначити замовлення на транспорт (усі можливі сценарії)
            deliveryService.AssignOrder(order1, bike);  // Успіх
            deliveryService.AssignOrder(order4, bike);  // Відмова: транспорт зайнятий
            deliveryService.AssignOrder(order3, car);   // Відмова: заважке для авто
            deliveryService.AssignOrder(order2, car);   // Успіх
            deliveryService.AssignOrder(order3, truck); // Успіх

            deliveryService.PrintReport();

            // 4. Доставка та оплата обома способами
            deliveryService.DeliverOrder(order4, new CashPayment()); // Помилка: транспорт не призначено
            deliveryService.DeliverOrder(order1, new CardPayment()); // Успіх: оплата карткою, Bike звільняється
            // Повторне призначення на звільнений Bike і доставка за готівку
            deliveryService.AssignOrder(order4, bike);               // Успіх
            deliveryService.DeliverOrder(order4, new CashPayment()); // Успіх: оплата готівкою
            deliveryService.DeliverOrder(order2, new CardPayment()); // Успіх: оплата карткою
            // 5. Фінальний звіт
            deliveryService.PrintReport();
      }
   }
}