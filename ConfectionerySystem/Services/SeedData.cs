using ConfectionerySystem.Models;

namespace ConfectionerySystem.Services;

/// <summary>Демонстрационный набор данных, чтобы приложение было наполнено при первом запуске.</summary>
public static class SeedData
{
    public static AppData Create()
    {
        var today = DateTime.Today;

        DateTime At(int dayOffset, int hour, int minute) => today.AddDays(dayOffset).AddHours(hour).AddMinutes(minute);

        var ingredients = new List<Ingredient>
        {
            new() { Id = 1, Name = "Мука пшеничная", Unit = "кг", PricePerUnit = 85m, StockQuantity = 24m, MinStock = 5m, Supplier = "Мелькомбинат №1", UpdatedAt = At(-1, 9, 0) },
            new() { Id = 2, Name = "Сахар", Unit = "кг", PricePerUnit = 95m, StockQuantity = 18m, MinStock = 4m, Supplier = "СахарТорг", UpdatedAt = At(-1, 9, 0) },
            new() { Id = 3, Name = "Сливочное масло 82,5%", Unit = "кг", PricePerUnit = 980m, StockQuantity = 7.5m, MinStock = 2m, Supplier = "Молочная ферма", UpdatedAt = At(-2, 10, 0) },
            new() { Id = 4, Name = "Яйца куриные", Unit = "шт", PricePerUnit = 14m, StockQuantity = 120m, MinStock = 30m, Supplier = "Птицефабрика «Рассвет»", UpdatedAt = At(-1, 8, 30) },
            new() { Id = 5, Name = "Сливки 33%", Unit = "л", PricePerUnit = 420m, StockQuantity = 5m, MinStock = 1.5m, Supplier = "Молочная ферма", UpdatedAt = At(-1, 8, 30) },
            new() { Id = 6, Name = "Шоколад тёмный 70%", Unit = "кг", PricePerUnit = 1450m, StockQuantity = 4.2m, MinStock = 1m, Supplier = "Какао-Импорт", UpdatedAt = At(-3, 12, 0) },
            new() { Id = 7, Name = "Сыр творожный", Unit = "кг", PricePerUnit = 720m, StockQuantity = 3.1m, MinStock = 1m, Supplier = "Молочная ферма", UpdatedAt = At(-1, 9, 0) },
            new() { Id = 8, Name = "Сахарная пудра", Unit = "кг", PricePerUnit = 160m, StockQuantity = 1.8m, MinStock = 2m, Supplier = "СахарТорг", UpdatedAt = At(-4, 11, 0) },
            new() { Id = 9, Name = "Какао-порошок", Unit = "кг", PricePerUnit = 690m, StockQuantity = 2.4m, MinStock = 0.5m, Supplier = "Какао-Импорт", UpdatedAt = At(-3, 12, 0) },
            new() { Id = 10, Name = "Ванильный экстракт", Unit = "л", PricePerUnit = 3200m, StockQuantity = 0.35m, MinStock = 0.1m, Supplier = "Кондитер-Опт", UpdatedAt = At(-5, 10, 0) },
            new() { Id = 11, Name = "Миндальная мука", Unit = "кг", PricePerUnit = 1250m, StockQuantity = 1.2m, MinStock = 0.4m, Supplier = "Орех-Трейд", UpdatedAt = At(-2, 14, 0) },
            new() { Id = 12, Name = "Ягодный конфитюр", Unit = "кг", PricePerUnit = 540m, StockQuantity = 3.6m, MinStock = 1m, Supplier = "Кондитер-Опт", UpdatedAt = At(-2, 14, 0) }
        };

        var recipes = new List<Recipe>
        {
            new()
            {
                Id = 1,
                Name = "Торт «Три шоколада»",
                Category = "Торт",
                Description = "Насыщенный шоколадный бисквит с кремом из тёмного шоколада и сливок.",
                WeightGrams = 1400m,
                PackagingCost = 120m,
                LaborCost = 450m,
                MarkupPercent = 70m,
                Ingredients = new()
                {
                    new() { IngredientId = 1, Quantity = 0.16m },
                    new() { IngredientId = 2, Quantity = 0.20m },
                    new() { IngredientId = 3, Quantity = 0.18m },
                    new() { IngredientId = 4, Quantity = 4m },
                    new() { IngredientId = 5, Quantity = 0.35m },
                    new() { IngredientId = 6, Quantity = 0.32m },
                    new() { IngredientId = 8, Quantity = 0.08m },
                    new() { IngredientId = 9, Quantity = 0.05m },
                    new() { IngredientId = 10, Quantity = 0.01m }
                }
            },
            new()
            {
                Id = 2,
                Name = "Торт «Красный бархат»",
                Category = "Торт",
                Description = "Бархатистые коржи с какао и нежный крем на творожном сыре.",
                WeightGrams = 1200m,
                PackagingCost = 110m,
                LaborCost = 420m,
                MarkupPercent = 65m,
                Ingredients = new()
                {
                    new() { IngredientId = 1, Quantity = 0.24m },
                    new() { IngredientId = 2, Quantity = 0.22m },
                    new() { IngredientId = 3, Quantity = 0.15m },
                    new() { IngredientId = 4, Quantity = 3m },
                    new() { IngredientId = 5, Quantity = 0.20m },
                    new() { IngredientId = 7, Quantity = 0.35m },
                    new() { IngredientId = 8, Quantity = 0.10m },
                    new() { IngredientId = 9, Quantity = 0.03m },
                    new() { IngredientId = 12, Quantity = 0.12m }
                }
            },
            new()
            {
                Id = 3,
                Name = "Чизкейк «Нью-Йорк»",
                Category = "Чизкейк",
                Description = "Классический сливочный чизкейк на тонкой песочной основе.",
                WeightGrams = 1100m,
                PackagingCost = 100m,
                LaborCost = 380m,
                MarkupPercent = 60m,
                Ingredients = new()
                {
                    new() { IngredientId = 1, Quantity = 0.04m },
                    new() { IngredientId = 2, Quantity = 0.15m },
                    new() { IngredientId = 4, Quantity = 3m },
                    new() { IngredientId = 5, Quantity = 0.15m },
                    new() { IngredientId = 7, Quantity = 0.60m },
                    new() { IngredientId = 8, Quantity = 0.05m },
                    new() { IngredientId = 10, Quantity = 0.008m },
                    new() { IngredientId = 12, Quantity = 0.10m }
                }
            },
            new()
            {
                Id = 4,
                Name = "Торт «Малиновое облако»",
                Category = "Торт",
                Description = "Миндальные коржи, лёгкий сливочный крем и ягодная прослойка.",
                WeightGrams = 1300m,
                PackagingCost = 130m,
                LaborCost = 480m,
                MarkupPercent = 75m,
                Ingredients = new()
                {
                    new() { IngredientId = 2, Quantity = 0.20m },
                    new() { IngredientId = 3, Quantity = 0.12m },
                    new() { IngredientId = 4, Quantity = 5m },
                    new() { IngredientId = 5, Quantity = 0.40m },
                    new() { IngredientId = 8, Quantity = 0.12m },
                    new() { IngredientId = 10, Quantity = 0.01m },
                    new() { IngredientId = 11, Quantity = 0.20m },
                    new() { IngredientId = 12, Quantity = 0.25m }
                }
            },
            new()
            {
                Id = 5,
                Name = "Капкейки «Ваниль»",
                Category = "Капкейки",
                Description = "Набор из шести ванильных капкейков с кремом и сахарной пудрой.",
                WeightGrams = 420m,
                PackagingCost = 60m,
                LaborCost = 180m,
                MarkupPercent = 80m,
                Ingredients = new()
                {
                    new() { IngredientId = 1, Quantity = 0.12m },
                    new() { IngredientId = 2, Quantity = 0.10m },
                    new() { IngredientId = 3, Quantity = 0.08m },
                    new() { IngredientId = 4, Quantity = 2m },
                    new() { IngredientId = 5, Quantity = 0.10m },
                    new() { IngredientId = 8, Quantity = 0.05m },
                    new() { IngredientId = 10, Quantity = 0.005m }
                }
            }
        };

        var clients = new List<Client>
        {
            new() { Id = 1, FullName = "Анна Соколова", Phone = "+7 (916) 555-12-34", Email = "anna.sokolova@example.com", Address = "ул. Лесная, 12, кв. 45", DiscountPercent = 5, Notes = "Любит меньше сахара", CreatedAt = today.AddDays(-180) },
            new() { Id = 2, FullName = "Михаил Орлов", Phone = "+7 (903) 555-77-21", Email = "m.orlov@example.com", Address = "пр-т Мира, 48, кв. 9", DiscountPercent = 0, Notes = "Корпоративные заказы для офиса", CreatedAt = today.AddDays(-95) },
            new() { Id = 3, FullName = "Екатерина Волкова", Phone = "+7 (925) 555-40-18", Email = "kate.volkova@example.com", Address = "ул. Садовая, 7", DiscountPercent = 10, Notes = "Постоянный клиент", CreatedAt = today.AddDays(-240) },
            new() { Id = 4, FullName = "Дмитрий Лебедев", Phone = "+7 (977) 555-63-02", Email = "lebedev@example.com", Address = "ул. Гоголя, 15", DiscountPercent = 0, Notes = "", CreatedAt = today.AddDays(-42) },
            new() { Id = 5, FullName = "Ольга Морозова", Phone = "+7 (926) 555-88-51", Email = "morozova@example.com", Address = "ул. Цветочная, 3", DiscountPercent = 7, Notes = "Заказывает торты для семейных праздников", CreatedAt = today.AddDays(-120) },
            new() { Id = 6, FullName = "Илья Кузнецов", Phone = "+7 (915) 555-09-76", Email = "ilya.k@example.com", Address = "ул. Северная, 21", DiscountPercent = 0, Notes = "", CreatedAt = today.AddDays(-18) }
        };

        var couriers = new List<Courier>
        {
            new() { Id = 1, FullName = "Артём Белов", Phone = "+7 (999) 555-01-11", Vehicle = "Скутер Honda Dio", IsAvailable = true, Notes = "Центральный район" },
            new() { Id = 2, FullName = "Никита Громов", Phone = "+7 (999) 555-02-22", Vehicle = "Автомобиль Lada Vesta", IsAvailable = true, Notes = "Может перевозить крупные заказы" },
            new() { Id = 3, FullName = "Мария Лебедева", Phone = "+7 (999) 555-03-33", Vehicle = "Электровелосипед", IsAvailable = true, Notes = "Близкие адреса" },
            new() { Id = 4, FullName = "Павел Смирнов", Phone = "+7 (999) 555-04-44", Vehicle = "Автомобиль Kia Rio", IsAvailable = false, Notes = "Не на смене" },
            new() { Id = 5, FullName = "Виктория Орлова", Phone = "+7 (999) 555-05-55", Vehicle = "Скутер Yamaha", IsAvailable = true, Notes = "" }
        };

        var map = ingredients.ToDictionary(i => i.Id);
        var orders = new List<Order>();
        var nextNumber = 1;

        Order Make(
            int clientId,
            int recipeId,
            int quantity,
            OrderStatus status,
            DateTime createdAt,
            DateTime dueDate,
            DeliveryType deliveryType,
            int? courierId,
            string comment = "",
            DateTime? completedAt = null,
            bool writtenOff = true)
        {
            var client = clients.First(c => c.Id == clientId);
            var recipe = recipes.First(r => r.Id == recipeId);
            var totals = CostCalculator.CalculateOrderTotals(recipe, quantity, client.DiscountPercent, map);
            var number = nextNumber++;
            var order = new Order
            {
                Id = number,
                Number = $"З-{today.Year}-{number:D4}",
                ClientId = clientId,
                RecipeId = recipeId,
                Quantity = quantity,
                Status = status,
                CreatedAt = createdAt,
                DueDate = dueDate,
                CompletedAt = completedAt,
                DeliveryType = deliveryType,
                CourierId = deliveryType == DeliveryType.Courier ? courierId : null,
                DeliveryAddress = deliveryType == DeliveryType.Courier ? client.Address : string.Empty,
                Comment = comment,
                DiscountPercent = totals.DiscountPercent,
                Subtotal = totals.Subtotal,
                DiscountAmount = totals.DiscountAmount,
                TotalAmount = totals.TotalAmount,
                IngredientsWrittenOff = writtenOff,
                WrittenOffIngredients = writtenOff
                    ? recipe.Ingredients.Select(line => new OrderIngredientUsage
                    {
                        IngredientId = line.IngredientId,
                        Quantity = line.Quantity * quantity
                    }).ToList()
                    : new()
            };
            orders.Add(order);
            return order;
        }

        // Выданные сегодня заказы — формируют выручку текущего месяца.
        Make(1, 1, 1, OrderStatus.Delivered, At(-1, 10, 15), At(0, 12, 0), DeliveryType.Pickup, null, "Без надписи", At(0, 11, 40));
        Make(2, 3, 2, OrderStatus.Delivered, At(-1, 12, 30), At(0, 15, 0), DeliveryType.Courier, 1, "", At(0, 14, 20));
        Make(3, 2, 1, OrderStatus.Delivered, At(-1, 15, 5), At(0, 18, 0), DeliveryType.Pickup, null, "Свечи в комплект", At(0, 17, 30));

        // Активные заказы на разных этапах производства.
        Make(4, 5, 2, OrderStatus.Ready, At(0, 9, 10), At(1, 12, 0), DeliveryType.Pickup, null);
        Make(5, 4, 1, OrderStatus.Ready, At(0, 9, 45), At(1, 17, 0), DeliveryType.Courier, 2, "Позвонить за 20 минут до доставки");
        Make(1, 2, 1, OrderStatus.Decorating, At(0, 10, 20), At(1, 18, 0), DeliveryType.Pickup, null, "Надпись «С днём рождения, мама!»");
        Make(6, 1, 2, OrderStatus.Decorating, At(0, 11, 5), At(2, 14, 0), DeliveryType.Courier, 1);
        Make(3, 3, 1, OrderStatus.Baking, At(0, 11, 40), At(2, 15, 0), DeliveryType.Courier, 3);
        Make(2, 1, 1, OrderStatus.Baking, At(0, 12, 10), At(2, 18, 0), DeliveryType.Pickup, null, "Для офиса, 8 порций");
        Make(5, 4, 1, OrderStatus.Accepted, At(0, 12, 45), At(3, 15, 0), DeliveryType.Courier, 2);
        Make(4, 5, 3, OrderStatus.Accepted, At(0, 13, 20), At(4, 11, 0), DeliveryType.Pickup, null, "Упаковать каждый набор отдельно");

        // Отменённый заказ: ингредиенты не списаны.
        Make(6, 3, 1, OrderStatus.Cancelled, At(-1, 16, 0), At(1, 12, 0), DeliveryType.Pickup, null, "Клиент перенёс заказ", null, writtenOff: false);

        return new AppData
        {
            Clients = clients,
            Ingredients = ingredients,
            Recipes = recipes,
            Orders = orders,
            Couriers = couriers
        };
    }
}
