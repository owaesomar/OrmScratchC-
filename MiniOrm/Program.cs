using MiniOrm.Data;
using MiniOrm.Models;

var connStr = Environment.GetEnvironmentVariable("MINIORM_CONN");

if (string.IsNullOrWhiteSpace(connStr))
{
    Console.WriteLine("Set MINIORM_CONN first.");
    Console.WriteLine("Example:");
    Console.WriteLine("export MINIORM_CONN='Host=localhost;Port=5432;Database=miniormdb;Username=postgres;Password=yourpassword'");
    return;
}

using var db = new AppDbContext(connStr);

Console.WriteLine("Step 1: Entities use [Table], [Column], and [PrimaryKey].");
Console.WriteLine("Step 2: AppDbContext registers DbSet<Product> and DbSet<Order>.");
Console.WriteLine("Step 3: Migrations should be applied before this demo.");

var keyboard = new Product
{
    Name = "Keyboard",
    Price = 89.99m,
    Discount = null,
    InStock = true
};

var id = db.Products.Insert(keyboard);
Console.WriteLine($"Step 4: Inserted Product Id={id}, Discount=NULL");

var found = db.Products.FindById(id);
Console.WriteLine($"Step 5: Found -> {found!.Name}, Price={found.Price}, Discount={(found.Discount == null ? "NULL" : found.Discount)}");

found.Price = 79.99m;
found.Discount = 5.00m;
db.Products.Update(found);
Console.WriteLine("Updated -> Price=79.99, Discount=5.00");

var all = db.Products.GetAll().ToList();
Console.WriteLine($"GetAll -> {all.Count} product(s)");

db.Products.Delete(id);
Console.WriteLine($"Deleted Id={id}");

Console.WriteLine($"Final state -> {db.Products.GetAll().Count()} products remaining");
