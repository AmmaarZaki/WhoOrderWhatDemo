using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Customers.Entities;
using WhoOrderWhat.DataAccess.Orders.Entities;
using WhoOrderWhat.DataAccess.Products.Entities;
using WhoOrderWhat.DataAccess.Solutions.Entities;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Solutions.Enums;

namespace WhoOrderWhat.Repository.Workspaces;

/// <summary>The fictional bakery each visitor starts with. All names and contact details are invented.</summary>
public static class SampleData
{
    public static void AddTo(AppDbContext context, Guid workspaceId, DateTime now)
    {
        CustomerEntity Customer(string name, string email, string phone, string address) => new()
        {
            Id = Guid.NewGuid(), WorkspaceId = workspaceId, Name = name, Email = email, Phone = phone, Address = address
        };

        ProductEntity Product(string name, decimal price, ProductStatus status = ProductStatus.Active) => new()
        {
            Id = Guid.NewGuid(), WorkspaceId = workspaceId, Name = name, Price = price, Status = status
        };

        SolutionEntity Solution(string name, decimal price) => new()
        {
            Id = Guid.NewGuid(), WorkspaceId = workspaceId, Name = name, Price = price, Status = SolutionStatus.Active
        };

        var sarah = Customer("Sarah Tan", "sarah.tan@mail.example", "020 7946 0101", "4 Maple Street, London");
        var john = Customer("John Miller", "john.miller@mail.example", "020 7946 0102", "27 Station Road, London");
        var maya = Customer("Maya Patel", "maya.patel@mail.example", "020 7946 0103", "9 Orchard Close, London");
        var tom = Customer("Tom Baker", "tom.baker@mail.example", "020 7946 0104", "61 High Street, London");
        var aisha = Customer("Aisha Rahman", "aisha.rahman@mail.example", "020 7946 0105", "15 Park View, London");

        var cake = Product("Chocolate Fudge Cake", 28m);
        var cupcake = Product("Red Velvet Cupcake", 3.50m);
        var sourdough = Product("Sourdough Loaf", 4.80m);
        var muffin = Product("Banana Muffin", 2.80m);
        var croissant = Product("Butter Croissant", 2.60m);
        var cinnamonRoll = Product("Cinnamon Roll", 3.20m);
        var biscotti = Product("Almond Biscotti", 1.90m);
        var pumpkinBread = Product("Pumpkin Bread", 5.50m, ProductStatus.Inactive);

        var workshop = Solution("Baking Workshop", 45m);
        var consultation = Solution("Wedding Cake Consultation", 30m);
        var decorating = Solution("Cake Decorating Class", 55m);

        context.Customers.AddRange(sarah, john, maya, tom, aisha);
        context.Products.AddRange(cake, cupcake, sourdough, muffin, croissant, cinnamonRoll, biscotti, pumpkinBread);
        context.Solutions.AddRange(workshop, consultation, decorating);

        // Dates are relative to now, so the sample orders always look recent.
        DateTime Day(int offset, int hour = 12) => now.Date.AddDays(offset).AddHours(hour);

        static ProductOrderEntity Line(ProductEntity product, int quantity, DateTime delivery) => new()
        {
            ProductId = product.Id, Quantity = quantity, PriceAtOrderCreation = product.Price, DeliveryDate = delivery
        };

        static SolutionOrderEntity Booking(SolutionEntity solution, DateTime at) => new()
        {
            SolutionId = solution.Id, PriceAtOrderCreation = solution.Price, DeliveryDate = at
        };

        void Order(int number, CustomerEntity customer, int placedDaysAgo, OrderStatus status, string? note,
            List<ProductOrderEntity> products, List<SolutionOrderEntity> solutions) =>
            context.Orders.Add(new OrderEntity
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                Number = number,
                CustomerId = customer.Id,
                OrderDate = Day(-placedDaysAgo, 9),
                Status = status,
                Note = note,
                Products = products,
                Solutions = solutions,
                TotalPrice = products.Sum(x => x.PriceAtOrderCreation * x.Quantity)
                             + solutions.Sum(x => x.PriceAtOrderCreation)
            });

        Order(1, tom, 9, OrderStatus.Completed, null,
            [Line(sourdough, 2, Day(-7)), Line(croissant, 6, Day(-7))], []);
        Order(2, aisha, 6, OrderStatus.Cancelled, "customer is travelling that week",
            [], [Booking(decorating, Day(-1, 14))]);
        Order(3, maya, 2, OrderStatus.Pending, "write Happy Birthday Leo on the cake",
            [Line(cake, 1, Day(2)), Line(cupcake, 12, Day(2))], []);
        Order(4, john, 1, OrderStatus.Pending, "no nuts please",
            [Line(cinnamonRoll, 4, Day(3))], [Booking(workshop, Day(5, 10))]);
    }
}
