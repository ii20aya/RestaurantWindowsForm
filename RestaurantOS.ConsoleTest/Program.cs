using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using RestaurantOS.Data.Context;
using RestaurantOS.Data.Models;
using RestaurantOS.Data.Models.Enums;
using RestaurantOS.Services.Implementations;
using RestaurantOS.Services.Interfaces;

//  DI 
var services = new ServiceCollection();

services.AddDbContext<RestaurantDbContext>(options =>
    options.UseInMemoryDatabase("RestaurantTestDB")
           .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

services.AddScoped<ICategoryService, CategoryService>();
services.AddScoped<IProductService, ProductService>();
services.AddScoped<IInventoryService, InventoryService>();
services.AddScoped<IUserService, UserService>();
services.AddScoped<IOrderService, OrderService>();
services.AddScoped<IOrderItemService, OrderItemService>();
services.AddScoped<IPaymentService, PaymentService>();
services.AddScoped<IDailyReportService, DailyReportService>();

var provider = services.BuildServiceProvider();

//  Helper
static void Header(string title)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($" {title,-50}");
    Console.ResetColor();
}

static void Pass(string msg)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  ✔ {msg}");
    Console.ResetColor();
}

static void Fail(string msg)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"  ✘ {msg}");
    Console.ResetColor();
}

int passed = 0, failed = 0;

void Assert(bool condition, string description)
{
    if (condition) { Pass(description); passed++; }
    else { Fail(description); failed++; }
}

Console.ForegroundColor = ConsoleColor.Yellow;

Console.WriteLine("   RestaurantOS — Full Service Test Suite");

Console.ResetColor();


//  1. CategoryService 
Header("1. CategoryService");
using (var scope = provider.CreateScope())
{
    var svc = scope.ServiceProvider.GetRequiredService<ICategoryService>();

    var cat1 = await svc.AddAsync(new Category { Name = "Beverages", Description = "All beverages" });
    var cat2 = await svc.AddAsync(new Category { Name = "Main Dishes" });
    Assert(cat1.Id ==1 , "AddAsync — returns Category with a valid Id");

    var all = await svc.GetAllAsync();
    Assert(all.Count == 2, "GetAllAsync — returns exactly 2 categories");

    var found = await svc.GetByIdAsync(cat1.Id);
    Assert(found?.Name == "Beverages", "GetByIdAsync — returns the correct category");

    var notFound = await svc.GetByIdAsync(9999);
    Assert(notFound == null, "GetByIdAsync — returns null when Id does not exist");

    cat1.Description = "Hot and cold beverages";
    var updated = await svc.UpdateAsync(cat1);
    Assert(updated.Description == "Hot and cold beverages", "UpdateAsync — updates the Description field");

    Assert(await svc.NameExistsAsync("Beverages"), "NameExistsAsync — returns true for an existing name");
    Assert(!await svc.NameExistsAsync("Not Existing"), "NameExistsAsync — returns false for a new name");
    Assert(!await svc.NameExistsAsync("Beverages", cat1.Id), "NameExistsAsync — excludes the given Id (edit scenario)");

    var count = await svc.GetProductCountAsync(cat1.Id);
    Assert(count == 0, "GetProductCountAsync — returns 0 when category has no products");

    bool deleted = await svc.DeleteAsync(cat2.Id);
    Assert(deleted, "DeleteAsync — deletes an empty category successfully");

    bool deletedFake = await svc.DeleteAsync(9999);
    Assert(!deletedFake, "DeleteAsync — returns false when Id does not exist");
}


//  2. ProductService

Header("2. ProductService");
using (var scope = provider.CreateScope())
{
    var catSvc = scope.ServiceProvider.GetRequiredService<ICategoryService>();
    var prodSvc = scope.ServiceProvider.GetRequiredService<IProductService>();

    var cat = await catSvc.AddAsync(new Category { Name = "Fast Food" });

    var p1 = await prodSvc.AddAsync(new Product { Name = "Burger", CategoryId = cat.Id, Price = 50, Description = "Beef burger", IsAvailable = true });
    var p2 = await prodSvc.AddAsync(new Product { Name = "Pizza", CategoryId = cat.Id, Price = 80, IsAvailable = false });
    var p3 = await prodSvc.AddAsync(new Product { Name = "Pasta", CategoryId = cat.Id, Price = 40, Description = "Chicken pasta", IsAvailable = true });

    Assert(p1.Id > 0, "AddAsync — adds product and returns valid Id");

    var all = await prodSvc.GetAllAsync();
    Assert(all.Count >= 3, "GetAllAsync — returns all products");

    var found = await prodSvc.GetByIdAsync(p1.Id);
    Assert(found?.Name == "Burger", "GetByIdAsync — returns the correct product");

    var available = await prodSvc.GetAvailableAsync();
    Assert(available.All(p => p.IsAvailable), "GetAvailableAsync — all returned products have IsAvailable = true");

    var byCat = await prodSvc.GetByCategoryAsync(cat.Id);
    Assert(byCat.Count == 3, "GetByCategoryAsync — returns products in the correct category");

    var searchName = await prodSvc.SearchAsync("Burger");
    Assert(searchName.Any(p => p.Name == "Burger"), "SearchAsync — finds product by name");

    var searchDesc = await prodSvc.SearchAsync("Chicken");
    Assert(searchDesc.Any(p => p.Name == "Pasta"), "SearchAsync — finds product by description");

    var noResult = await prodSvc.SearchAsync("zzzzz");
    Assert(noResult.Count == 0, "SearchAsync — returns empty list when no match found");

    bool toggled = await prodSvc.ToggleAvailabilityAsync(p1.Id);
    var afterToggle = await prodSvc.GetByIdAsync(p1.Id);
    Assert(toggled && afterToggle!.IsAvailable == false, "ToggleAvailabilityAsync — flips availability correctly");

    await prodSvc.ToggleAvailabilityAsync(p1.Id); // toggle back

    bool priceUpdated = await prodSvc.UpdatePriceAsync(p1.Id, 60);
    var afterPrice = await prodSvc.GetByIdAsync(p1.Id);
    Assert(priceUpdated && afterPrice!.Price == 60, "UpdatePriceAsync — updates the price correctly");

    bool negPrice = await prodSvc.UpdatePriceAsync(p1.Id, -10);
    Assert(!negPrice, "UpdatePriceAsync — rejects a negative price");

    Assert(await prodSvc.NameExistsAsync("Burger", cat.Id), "NameExistsAsync — returns true for existing name");
    Assert(!await prodSvc.NameExistsAsync("Not Existing", cat.Id), "NameExistsAsync — returns false for a new name");
    Assert(!await prodSvc.NameExistsAsync("Burger", cat.Id, p1.Id), "NameExistsAsync — excludes same Id (edit scenario)");

    var withInv = await prodSvc.GetWithInventoryAsync();
    Assert(withInv.Count >= 3, "GetWithInventoryAsync — returns products with inventory data");

    bool del = await prodSvc.DeleteAsync(p2.Id);
    Assert(del, "DeleteAsync — deletes existing product");
    Assert(!await prodSvc.DeleteAsync(9999), "DeleteAsync — returns false for fake Id");
}


//  3. UserService 
Header("3. UserService");
using (var scope = provider.CreateScope())
{
    var svc = scope.ServiceProvider.GetRequiredService<IUserService>();

    var admin = await svc.AddAsync(new User { Username = "admin", Role = UserRole.Admin }, "Admin@123");
    var cashier = await svc.AddAsync(new User { Username = "cashier1", Role = UserRole.Cashier }, "Cash@123");

    Assert(admin.Id > 0, "AddAsync — adds user and returns valid Id");
    Assert(admin.PasswordHash != "Admin@123", "AddAsync — password is hashed (not plain text)");

    var all = await svc.GetAllAsync();
    Assert(all.Count >= 2, "GetAllAsync — returns all users");

    var found = await svc.GetByIdAsync(admin.Id);
    Assert(found?.Username == "admin", "GetByIdAsync — returns the correct user");

    var loggedIn = await svc.LoginAsync("admin", "Admin@123");
    Assert(loggedIn != null, "LoginAsync — returns User when credentials are correct");

    var wrongPass = await svc.LoginAsync("admin", "wrongpass");
    Assert(wrongPass == null, "LoginAsync — returns null when password is wrong");

    var wrongUser = await svc.LoginAsync("nobody", "Admin@123");
    Assert(wrongUser == null, "LoginAsync — returns null when username does not exist");

    bool changed = await svc.ChangePasswordAsync(admin.Id, "Admin@123", "NewAdmin@456");
    Assert(changed, "ChangePasswordAsync — succeeds with the correct old password");

    bool wrongOld = await svc.ChangePasswordAsync(admin.Id, "wrongOld", "anything");
    Assert(!wrongOld, "ChangePasswordAsync — rejects wrong old password");

    var loginNewPass = await svc.LoginAsync("admin", "NewAdmin@456");
    Assert(loginNewPass != null, "LoginAsync — works with new password after change");

    bool toggled = await svc.ToggleActiveAsync(cashier.Id);
    var afterToggle = await svc.GetByIdAsync(cashier.Id);
    Assert(toggled && afterToggle!.IsActive == false, "ToggleActiveAsync — deactivates the user");

    var inactiveLogin = await svc.LoginAsync("cashier1", "Cash@123");
    Assert(inactiveLogin == null, "LoginAsync — rejects login for inactive user");

    await svc.ToggleActiveAsync(cashier.Id); // toggle back

    var admins = await svc.GetByRoleAsync("Admin");
    var cashiers = await svc.GetByRoleAsync("Cashier");
    Assert(admins.All(u => u.Role == UserRole.Admin), "GetByRoleAsync — returns only Admins");
    Assert(cashiers.All(u => u.Role == UserRole.Cashier), "GetByRoleAsync — returns only Cashiers");

    Assert(await svc.UsernameExistsAsync("admin"), "UsernameExistsAsync — returns true for existing username");
    Assert(!await svc.UsernameExistsAsync("notexist"), "UsernameExistsAsync — returns false for a new username");
    Assert(!await svc.UsernameExistsAsync("admin", admin.Id), "UsernameExistsAsync — excludes same user (edit scenario)");

    admin.Username = "admin_updated";
    var updatedUser = await svc.UpdateAsync(admin);
    Assert(updatedUser.Username == "admin_updated", "UpdateAsync — updates user data correctly");

    var tempUser = await svc.AddAsync(new User { Username = "temp" }, "Temp@123");
    bool deleted = await svc.DeleteAsync(tempUser.Id);
    Assert(deleted, "DeleteAsync — deletes existing user");
    Assert(!await svc.DeleteAsync(9999), "DeleteAsync — returns false for fake Id");
}


//  4. InventoryService
Header("4. InventoryService");
using (var scope = provider.CreateScope())
{
    var catSvc = scope.ServiceProvider.GetRequiredService<ICategoryService>();
    var prodSvc = scope.ServiceProvider.GetRequiredService<IProductService>();
    var invSvc = scope.ServiceProvider.GetRequiredService<IInventoryService>();

    var cat = await catSvc.AddAsync(new Category { Name = "Inventory Test" });
    var prod = await prodSvc.AddAsync(new Product { Name = "Test Product", CategoryId = cat.Id, Price = 10 });

    var inv = await invSvc.AddAsync(new InventoryItem
    {
        ProductId = prod.Id,
        Quantity = 50,
        LowStockAlertThreshold = 10
    });

    Assert(inv.Id > 0, "AddAsync — adds inventory item and returns valid Id");

    var all = await invSvc.GetAllAsync();
    Assert(all.Count >= 1, "GetAllAsync — returns all inventory items");

    var found = await invSvc.GetByIdAsync(inv.Id);
    Assert(found?.ProductId == prod.Id, "GetByIdAsync — returns the correct InventoryItem");

    var byProd = await invSvc.GetByProductAsync(prod.Id);
    Assert(byProd?.Id == inv.Id, "GetByProductAsync — returns inventory for the correct product");

    Assert(await invSvc.IsStockAvailableAsync(prod.Id, 20), "IsStockAvailableAsync — returns true when stock is sufficient");
    Assert(!await invSvc.IsStockAvailableAsync(prod.Id, 100), "IsStockAvailableAsync — returns false when stock is insufficient");

    bool dec = await invSvc.DecreaseQuantityAsync(prod.Id, 15);
    var afterDec = await invSvc.GetByProductAsync(prod.Id);
    Assert(dec && afterDec!.Quantity == 35, "DecreaseQuantityAsync — decreases quantity correctly");

    bool decFail = await invSvc.DecreaseQuantityAsync(prod.Id, 100);
    Assert(!decFail, "DecreaseQuantityAsync — rejects decrease when stock is insufficient");

    bool inc = await invSvc.IncreaseQuantityAsync(prod.Id, 10);
    var afterInc = await invSvc.GetByProductAsync(prod.Id);
    Assert(inc && afterInc!.Quantity == 45, "IncreaseQuantityAsync — increases quantity correctly");

    bool alert = await invSvc.SetLowStockAlertAsync(prod.Id, 5);
    var afterAlert = await invSvc.GetByProductAsync(prod.Id);
    Assert(alert && afterAlert!.LowStockAlertThreshold == 5, "SetLowStockAlertAsync — updates the alert threshold");

    bool alertNeg = await invSvc.SetLowStockAlertAsync(prod.Id, -1);
    Assert(!alertNeg, "SetLowStockAlertAsync — rejects a negative threshold value");

    await invSvc.DecreaseQuantityAsync(prod.Id, 42); // Qty = 3, threshold = 5 → low stock
    var lowStock = await invSvc.GetLowStockAsync();
    Assert(lowStock.Any(i => i.ProductId == prod.Id), "GetLowStockAsync — returns products that reached the low stock threshold");

    await invSvc.DecreaseQuantityAsync(prod.Id, 3); // Qty = 0
    int outOf = await invSvc.GetOutOfStockCountAsync();
    Assert(outOf >= 1, "GetOutOfStockCountAsync — counts out-of-stock products correctly");

    inv.Quantity = 100;
    var updated = await invSvc.UpdateAsync(inv);
    Assert(updated.Quantity == 100, "UpdateAsync — updates inventory data correctly");

    var tempCat = await catSvc.AddAsync(new Category { Name = "Temp Cat" });
    var tempProd = await prodSvc.AddAsync(new Product { Name = "Temp Prod", CategoryId = tempCat.Id, Price = 1 });
    var tempInv = await invSvc.AddAsync(new InventoryItem { ProductId = tempProd.Id, Quantity = 5 });
    bool deleted = await invSvc.DeleteAsync(tempInv.Id);
    Assert(deleted, "DeleteAsync — deletes existing inventory item");
    Assert(!await invSvc.DeleteAsync(9999), "DeleteAsync — returns false for fake Id");
}


//  5. OrderService 
Header("5. OrderService");
using (var scope = provider.CreateScope())
{
    var userSvc = scope.ServiceProvider.GetRequiredService<IUserService>();
    var catSvc = scope.ServiceProvider.GetRequiredService<ICategoryService>();
    var prodSvc = scope.ServiceProvider.GetRequiredService<IProductService>();
    var invSvc = scope.ServiceProvider.GetRequiredService<IInventoryService>();
    var orderSvc = scope.ServiceProvider.GetRequiredService<IOrderService>();

    var user = await userSvc.AddAsync(new User { Username = "order_tester", Role = UserRole.Cashier }, "Pass@123");
    var cat = await catSvc.AddAsync(new Category { Name = "Order Test" });
    var prod = await prodSvc.AddAsync(new Product { Name = "Order Product", CategoryId = cat.Id, Price = 25 });
    await invSvc.AddAsync(new InventoryItem { ProductId = prod.Id, Quantity = 100 });

    var order = await orderSvc.AddAsync(new Order { UserId = user.Id, Notes = "Test order" });
    Assert(order.Id > 0, "AddAsync — adds order and returns valid Id");
    Assert(order.Status == OrderStatus.Pending, "AddAsync — default status is Pending");

    var all = await orderSvc.GetAllAsync();
    Assert(all.Count >= 1, "GetAllAsync — returns orders");

    var found = await orderSvc.GetByIdAsync(order.Id);
    Assert(found?.Id == order.Id, "GetByIdAsync — returns the correct order");

    var pending = await orderSvc.GetByStatusAsync("Pending");
    Assert(pending.Any(o => o.Id == order.Id), "GetByStatusAsync — filters by Pending status correctly");

    var byUser = await orderSvc.GetByUserAsync(user.Id);
    Assert(byUser.Any(o => o.UserId == user.Id), "GetByUserAsync — returns orders for the correct user");

    var rangeOrders = await orderSvc.GetByDateRangeAsync(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(1));
    Assert(rangeOrders.Count >= 1, "GetByDateRangeAsync — returns orders within the date range");

    var todayOrders = await orderSvc.GetTodayOrdersAsync();
    Assert(todayOrders.Count >= 1, "GetTodayOrdersAsync — returns today's orders");

    bool statusUpdated = await orderSvc.UpdateStatusAsync(order.Id, "Completed");
    var afterStatus = await orderSvc.GetByIdAsync(order.Id);
    Assert(statusUpdated && afterStatus!.Status == OrderStatus.Completed, "UpdateStatusAsync — updates order status correctly");

    bool cancelCompleted = await orderSvc.CancelOrderAsync(order.Id);
    Assert(!cancelCompleted, "CancelOrderAsync — rejects cancelling a Completed order");

    var order2 = await orderSvc.AddAsync(new Order { UserId = user.Id });
    bool cancelled = await orderSvc.CancelOrderAsync(order2.Id);
    var afterCancel = await orderSvc.GetByIdAsync(order2.Id);
    Assert(cancelled && afterCancel!.Status == OrderStatus.Cancelled, "CancelOrderAsync — cancels a Pending order successfully");

    // FIX: re-fetch product to get accurate price, then re-fetch order after create to verify TotalAmount
    var freshProd = await prodSvc.GetByIdAsync(prod.Id);
    decimal expectedTotal = 2 * freshProd!.Price;

    var items = new List<OrderItem>
    {
        new OrderItem
        {
            ProductId = freshProd.Id,
            Quantity  = 2,
            UnitPrice = freshProd.Price,
            LineTotal = expectedTotal
        }
    };

    var order3 = await orderSvc.CreateOrderWithItemsAsync(new Order { UserId = user.Id }, items);
    var order3Fresh = await orderSvc.GetByIdAsync(order3.Id); // re-fetch to get persisted TotalAmount

    Assert(order3.Id > 0, "CreateOrderWithItemsAsync — adds order with items and returns valid Id");
    Assert(order3Fresh!.TotalAmount == expectedTotal,
           $"CreateOrderWithItemsAsync — TotalAmount is correct (expected {expectedTotal}, got {order3Fresh.TotalAmount})");

    var total = await orderSvc.RecalculateTotalAsync(order3.Id);
    Assert(total == expectedTotal, "RecalculateTotalAsync — recalculates total from items correctly");

    var details = await orderSvc.GetOrderDetailsAsync(order3.Id);
    Assert(details?.OrderItems.Count > 0, "GetOrderDetailsAsync — returns order with its items");

    order.Notes = "Updated note";
    var updOrder = await orderSvc.UpdateAsync(order);
    Assert(updOrder.Notes == "Updated note", "UpdateAsync — updates order data correctly");

    bool deleted = await orderSvc.DeleteAsync(order2.Id);
    Assert(deleted, "DeleteAsync — deletes existing order");
    Assert(!await orderSvc.DeleteAsync(9999), "DeleteAsync — returns false for fake Id");
}


//  6. OrderItemService 
Header("6. OrderItemService");
using (var scope = provider.CreateScope())
{
    var userSvc = scope.ServiceProvider.GetRequiredService<IUserService>();
    var catSvc = scope.ServiceProvider.GetRequiredService<ICategoryService>();
    var prodSvc = scope.ServiceProvider.GetRequiredService<IProductService>();
    var invSvc = scope.ServiceProvider.GetRequiredService<IInventoryService>();
    var orderSvc = scope.ServiceProvider.GetRequiredService<IOrderService>();
    var itemSvc = scope.ServiceProvider.GetRequiredService<IOrderItemService>();

    var user = await userSvc.AddAsync(new User { Username = "item_tester", Role = UserRole.Cashier }, "Pass@123");
    var cat = await catSvc.AddAsync(new Category { Name = "Item Test" });
    var prod1 = await prodSvc.AddAsync(new Product { Name = "Item 1", CategoryId = cat.Id, Price = 30 });
    var prod2 = await prodSvc.AddAsync(new Product { Name = "Item 2", CategoryId = cat.Id, Price = 20 });
    await invSvc.AddAsync(new InventoryItem { ProductId = prod1.Id, Quantity = 50 });
    await invSvc.AddAsync(new InventoryItem { ProductId = prod2.Id, Quantity = 50 });
    var order = await orderSvc.AddAsync(new Order { UserId = user.Id });

    var item1 = await itemSvc.AddToOrderAsync(order.Id, prod1.Id, 3);
    Assert(item1.Id > 0, "AddToOrderAsync — adds item successfully");
    Assert(item1.UnitPrice == 30, "AddToOrderAsync — UnitPrice is pulled from product automatically");
    Assert(item1.LineTotal == 90, "AddToOrderAsync — LineTotal = Qty × UnitPrice");

    var invAfterAdd = await invSvc.GetByProductAsync(prod1.Id);
    Assert(invAfterAdd!.Quantity == 47, "AddToOrderAsync — inventory is decreased automatically");

    try
    {
        await itemSvc.AddToOrderAsync(order.Id, prod1.Id, 9999);
        Fail("AddToOrderAsync — should throw exception when stock is insufficient");
    }
    catch (InvalidOperationException)
    {
        Pass("AddToOrderAsync — throws exception when stock is insufficient"); passed++;
    }

    try
    {
        await itemSvc.AddToOrderAsync(order.Id, 9999, 1);
        Fail("AddToOrderAsync — should throw exception when product does not exist");
    }
    catch (InvalidOperationException)
    {
        Pass("AddToOrderAsync — throws exception when product does not exist"); passed++;
    }

    var item2 = await itemSvc.AddToOrderAsync(order.Id, prod2.Id, 2);
    var byOrder = await itemSvc.GetByOrderAsync(order.Id);
    Assert(byOrder.Count == 2, "GetByOrderAsync — returns all items in the order");

    var total = await itemSvc.GetOrderTotalAsync(order.Id);
    Assert(total == 130, "GetOrderTotalAsync — calculates total correctly (90 + 40)");

    bool qtyUpdated = await itemSvc.UpdateQuantityAsync(item1.Id, 5);
    var afterQty = await itemSvc.GetByIdAsync(item1.Id);
    Assert(qtyUpdated && afterQty!.Quantity == 5, "UpdateQuantityAsync — updates quantity correctly");
    Assert(afterQty!.LineTotal == 150, "UpdateQuantityAsync — recalculates LineTotal after quantity update");

    bool zeroQty = await itemSvc.UpdateQuantityAsync(item1.Id, 0);
    Assert(!zeroQty, "UpdateQuantityAsync — rejects quantity of 0 or negative");

    bool removed = await itemSvc.RemoveFromOrderAsync(item2.Id);
    var afterRemove = await itemSvc.GetByOrderAsync(order.Id);
    Assert(removed && afterRemove.Count == 1, "RemoveFromOrderAsync — removes item from order");

    var invAfterRemove = await invSvc.GetByProductAsync(prod2.Id);
    Assert(invAfterRemove!.Quantity == 50, "RemoveFromOrderAsync — restores quantity back to inventory");

    var all = await itemSvc.GetAllAsync();
    Assert(all.Count >= 1, "GetAllAsync — returns order items");

    var directItem = await itemSvc.AddAsync(new OrderItem
    {
        OrderId = order.Id,
        ProductId = prod1.Id,
        Quantity = 1,
        UnitPrice = 30
    });
    Assert(directItem.LineTotal == 30, "AddAsync — calculates LineTotal automatically");

    directItem.Quantity = 2;
    directItem.UnitPrice = 30;
    var updItem = await itemSvc.UpdateAsync(directItem);
    Assert(updItem.LineTotal == 60, "UpdateAsync — recalculates LineTotal on update");

    bool del = await itemSvc.DeleteAsync(directItem.Id);
    Assert(del, "DeleteAsync — deletes existing item");
    Assert(!await itemSvc.DeleteAsync(9999), "DeleteAsync — returns false for fake Id");
}



//  7. PaymentService 
Header("7. PaymentService");
using (var scope = provider.CreateScope())
{
    var userSvc = scope.ServiceProvider.GetRequiredService<IUserService>();
    var catSvc = scope.ServiceProvider.GetRequiredService<ICategoryService>();
    var prodSvc = scope.ServiceProvider.GetRequiredService<IProductService>();
    var invSvc = scope.ServiceProvider.GetRequiredService<IInventoryService>();
    var orderSvc = scope.ServiceProvider.GetRequiredService<IOrderService>();
    var itemSvc = scope.ServiceProvider.GetRequiredService<IOrderItemService>();
    var paymentSvc = scope.ServiceProvider.GetRequiredService<IPaymentService>();

    var user = await userSvc.AddAsync(new User { Username = "pay_tester", Role = UserRole.Cashier }, "Pass@123");
    var cat = await catSvc.AddAsync(new Category { Name = "Payment Test" });
    var prod = await prodSvc.AddAsync(new Product { Name = "Payment Product", CategoryId = cat.Id, Price = 100 });
    await invSvc.AddAsync(new InventoryItem { ProductId = prod.Id, Quantity = 100 });

    var order1 = await orderSvc.AddAsync(new Order { UserId = user.Id });
    await itemSvc.AddToOrderAsync(order1.Id, prod.Id, 1);

    var order2 = await orderSvc.AddAsync(new Order { UserId = user.Id });
    await itemSvc.AddToOrderAsync(order2.Id, prod.Id, 2);

    var pay1 = await paymentSvc.ProcessPaymentAsync(order1.Id, 100, "Cash");
    Assert(pay1.Id > 0, "ProcessPaymentAsync — processes Cash payment successfully");
    Assert(pay1.Method == PaymentMethod.Cash, "ProcessPaymentAsync — Method is set correctly");

    var o1After = await orderSvc.GetByIdAsync(order1.Id);
    Assert(o1After!.Status == OrderStatus.Completed, "ProcessPaymentAsync — order status changes to Completed");

    try
    {
        await paymentSvc.ProcessPaymentAsync(order1.Id, 100, "Card");
        Fail("ProcessPaymentAsync — should throw exception when order is already paid");
    }
    catch (InvalidOperationException)
    {
        Pass("ProcessPaymentAsync — throws exception when order is already paid"); passed++;
    }

    try
    {
        await paymentSvc.ProcessPaymentAsync(9999, 100, "Cash");
        Fail("ProcessPaymentAsync — should throw exception when order does not exist");
    }
    catch (InvalidOperationException)
    {
        Pass("ProcessPaymentAsync — throws exception when order does not exist"); passed++;
    }

    var pay2 = await paymentSvc.ProcessPaymentAsync(order2.Id, 200, "Card", "REF-001");
    Assert(pay2.Method == PaymentMethod.Card && pay2.Reference == "REF-001",
           "ProcessPaymentAsync — Card payment with Reference stored correctly");

    Assert(await paymentSvc.IsOrderPaidAsync(order1.Id), "IsOrderPaidAsync — returns true for a paid order");
    var order3 = await orderSvc.AddAsync(new Order { UserId = user.Id });
    Assert(!await paymentSvc.IsOrderPaidAsync(order3.Id), "IsOrderPaidAsync — returns false for an unpaid order");

    var byOrder = await paymentSvc.GetByOrderAsync(order1.Id);
    Assert(byOrder?.OrderId == order1.Id, "GetByOrderAsync — returns payment linked to the correct order");

    var cashPayments = await paymentSvc.GetByMethodAsync("Cash");
    Assert(cashPayments.All(p => p.Method == PaymentMethod.Cash), "GetByMethodAsync — filters by Cash method correctly");

    var all = await paymentSvc.GetAllAsync();
    Assert(all.Count >= 2, "GetAllAsync — returns all payments");

    var foundPay = await paymentSvc.GetByIdAsync(pay1.Id);
    Assert(foundPay?.Id == pay1.Id, "GetByIdAsync — returns the correct payment");

    var dailyRev = await paymentSvc.GetDailyRevenueAsync(DateTime.Today);
    Assert(dailyRev >= 300, "GetDailyRevenueAsync — calculates today's revenue correctly");

    var rangeRev = await paymentSvc.GetRevenueByDateRangeAsync(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(1));
    Assert(rangeRev >= 300, "GetRevenueByDateRangeAsync — calculates revenue for date range correctly");

    var byDate = await paymentSvc.GetByDateRangeAsync(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(1));
    Assert(byDate.Count >= 2, "GetByDateRangeAsync — returns payments within the date range");

    var order4 = await orderSvc.AddAsync(new Order { UserId = user.Id });
    var directPay = await paymentSvc.AddAsync(new Payment
    {
        OrderId = order4.Id,
        Amount = 50,
        Method = PaymentMethod.MobileWallet
    });
    Assert(directPay.Id > 0, "AddAsync — adds payment directly");

    directPay.Amount = 55;
    var updPay = await paymentSvc.UpdateAsync(directPay);
    Assert(updPay.Amount == 55, "UpdateAsync — updates payment data correctly");

    bool del = await paymentSvc.DeleteAsync(directPay.Id);
    Assert(del, "DeleteAsync — deletes existing payment");
    Assert(!await paymentSvc.DeleteAsync(9999), "DeleteAsync — returns false for fake Id");
}


//  8. DailyReportService 
Header("8. DailyReportService");
using (var scope = provider.CreateScope())
{
    var userSvc = scope.ServiceProvider.GetRequiredService<IUserService>();
    var catSvc = scope.ServiceProvider.GetRequiredService<ICategoryService>();
    var prodSvc = scope.ServiceProvider.GetRequiredService<IProductService>();
    var invSvc = scope.ServiceProvider.GetRequiredService<IInventoryService>();
    var orderSvc = scope.ServiceProvider.GetRequiredService<IOrderService>();
    var itemSvc = scope.ServiceProvider.GetRequiredService<IOrderItemService>();
    var paymentSvc = scope.ServiceProvider.GetRequiredService<IPaymentService>();
    var reportSvc = scope.ServiceProvider.GetRequiredService<IDailyReportService>();

    var user = await userSvc.AddAsync(new User { Username = "report_tester", Role = UserRole.Admin }, "Pass@123");
    var cat = await catSvc.AddAsync(new Category { Name = "Report Test" });
    var prod = await prodSvc.AddAsync(new Product { Name = "Report Product", CategoryId = cat.Id, Price = 200 });
    await invSvc.AddAsync(new InventoryItem { ProductId = prod.Id, Quantity = 100 });

    var o1 = await orderSvc.AddAsync(new Order { UserId = user.Id });
    await itemSvc.AddToOrderAsync(o1.Id, prod.Id, 1);
    await paymentSvc.ProcessPaymentAsync(o1.Id, 200, "Cash");

    var o2 = await orderSvc.AddAsync(new Order { UserId = user.Id });
    await itemSvc.AddToOrderAsync(o2.Id, prod.Id, 2);
    await paymentSvc.ProcessPaymentAsync(o2.Id, 400, "Card");

    var report = await reportSvc.GenerateDailyReportAsync(DateTime.Today);
    Assert(report.Id > 0, "GenerateDailyReportAsync — generates today's report");
    Assert(report.TotalRevenue >= 600, "GenerateDailyReportAsync — TotalRevenue is correct");
    Assert(report.TotalProfit > 0, "GenerateDailyReportAsync — TotalProfit is calculated");
    Assert(report.TotalOrders >= 2, "GenerateDailyReportAsync — TotalOrders is correct");

    var reportAgain = await reportSvc.GenerateDailyReportAsync(DateTime.Today);
    Assert(reportAgain.Id == report.Id, "GenerateDailyReportAsync — updates existing report (no duplicate created)");

    var byDate = await reportSvc.GetByDateAsync(DateTime.Today);
    Assert(byDate?.Id == report.Id, "GetByDateAsync — returns today's report");

    var byDateNull = await reportSvc.GetByDateAsync(DateTime.Today.AddDays(-100));
    Assert(byDateNull == null, "GetByDateAsync — returns null when no report exists for that date");

    var manualReport = await reportSvc.AddAsync(new DailyReport
    {
        ReportDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
        TotalOrders = 5,
        TotalRevenue = 1000,
        TotalProfit = 300
    });
    Assert(manualReport.Id > 0, "AddAsync — adds a manual report directly");

    var all = await reportSvc.GetAllAsync();
    Assert(all.Count >= 2, "GetAllAsync — returns all reports");

    var foundRep = await reportSvc.GetByIdAsync(report.Id);
    Assert(foundRep?.Id == report.Id, "GetByIdAsync — returns the correct report");

    var range = await reportSvc.GetByDateRangeAsync(DateTime.Today.AddDays(-5), DateTime.Today.AddDays(1));
    Assert(range.Count >= 2, "GetByDateRangeAsync — returns reports within the date range");

    var totalRev = await reportSvc.GetTotalRevenueAsync(DateTime.Today.AddDays(-5), DateTime.Today.AddDays(1));
    Assert(totalRev >= 600, "GetTotalRevenueAsync — sums revenue over the date range correctly");

    var avgRev = await reportSvc.GetAverageDailyRevenueAsync(DateTime.Today.AddDays(-5), DateTime.Today.AddDays(1));
    Assert(avgRev > 0, "GetAverageDailyRevenueAsync — calculates average daily revenue");

    var avgEmpty = await reportSvc.GetAverageDailyRevenueAsync(DateTime.Today.AddDays(-200), DateTime.Today.AddDays(-100));
    Assert(avgEmpty == 0, "GetAverageDailyRevenueAsync — returns 0 when no reports exist in range");

    var bestDay = await reportSvc.GetBestDayAsync(DateTime.Today.AddDays(-5), DateTime.Today.AddDays(1));
    Assert(bestDay != null, "GetBestDayAsync — returns the best performing day");

    bool del = await reportSvc.DeleteAsync(manualReport.Id);
    Assert(del, "DeleteAsync — deletes existing report");
    Assert(!await reportSvc.DeleteAsync(9999), "DeleteAsync — returns false for fake Id");
}


//  9. CategoryService 
Header("9. CategoryService — Delete with existing Products");
using (var scope = provider.CreateScope())
{
    var catSvc = scope.ServiceProvider.GetRequiredService<ICategoryService>();
    var prodSvc = scope.ServiceProvider.GetRequiredService<IProductService>();

    var cat = await catSvc.AddAsync(new Category { Name = "Non-Deletable Category" });
    var prod = await prodSvc.AddAsync(new Product { Name = "Product Inside", CategoryId = cat.Id, Price = 10 });

    bool deleted = await catSvc.DeleteAsync(cat.Id);
    Assert(!deleted, "DeleteAsync — blocks deletion of a category that still has products");

    var count = await catSvc.GetProductCountAsync(cat.Id);
    Assert(count == 1, "GetProductCountAsync — counts existing products in the category");

    var products = await catSvc.GetProductsByCategoryAsync(cat.Id);
    Assert(products.Any(p => p.Name == "Product Inside"), "GetProductsByCategoryAsync — returns products in the category");
}

// ═══════════════════════════════════════════════════════════════════════════
//  Final 
Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("═══════════════════════════════════════════════════════");
Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine($"   Passed : {passed}");
Console.ForegroundColor = failed > 0 ? ConsoleColor.Red : ConsoleColor.Green;
Console.WriteLine($"  {(failed > 0 ? "✘" : "✔")} Failed : {failed}");
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine($"  Total   : {passed + failed}");
Console.WriteLine("═══════════════════════════════════════════════════════");
Console.ResetColor();

if (failed == 0)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("   All tests passed! ");
}
else
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("   Some tests failed. ");
}
Console.ResetColor();
Console.WriteLine();