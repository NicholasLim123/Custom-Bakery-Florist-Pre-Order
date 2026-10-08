using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Models;
using Custom_Bakery___Florist_Pre_Order.Enums;
using Custom_Bakery___Florist_Pre_Order.Services;
using Custom_Bakery___Florist_Pre_Order.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

if (args.FirstOrDefault() == "--http") { await HttpChecks.RunAsync(args[1]); return; }
if (args.FirstOrDefault() == "--thumbnails") { await ThumbnailChecks.RunAsync(); return; }
if (args.FirstOrDefault() == "--thumbnail-http") { await ThumbnailHttpChecks.RunAsync(args[1]); return; }
if (args.FirstOrDefault() == "--catalog-delete") { await CatalogDeletionChecks.RunAsync(); return; }

var connection = Environment.GetEnvironmentVariable("WORKFLOW_TEST_CONNECTION") ?? throw new InvalidOperationException("Set WORKFLOW_TEST_CONNECTION to an isolated test database.");
if (!connection.Contains("ButterBloom_Codex_Test", StringComparison.Ordinal)) throw new InvalidOperationException("Use a database named ButterBloom_Codex_Test… to avoid changing real data.");
var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options;
AppDbContext Context() => new(options);
var clock = new FixedClock();
await using var db = Context();
await db.Database.MigrateAsync();
await SampleData.InitializeAsync(db, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["SeedSampleCatalog"] = "true" }).Build());
var customer = new Customer { CustomerName = "tester-" + Guid.NewGuid().ToString("N")[..8], Email = Guid.NewGuid() + "@example.test", PasswordHash = "", Status = UserStatus.Active };
customer.PasswordHash = new PasswordHasher<Customer>().HashPassword(customer, "Test-password-2026!");
db.Add(customer); await db.SaveChangesAsync();
var service = new OrderService(db, clock);
var product = await db.Products.OrderBy(p => p.ProductID).FirstAsync();
var groups = await db.ProductOptionGroups.Include(g => g.ProductOptions).Where(g => g.CategoryID == product.CategoryID).ToListAsync();
var selected = groups.Where(g => g.MinSelections > 0).Select(g => g.ProductOptions.First().OptionID).ToList();
var extra = groups.First(g => g.MaxSelections > 1).ProductOptions.First();
selected.Add(extra.OptionID);
CartLine Line() => new() { ProductID = product.ProductID, Quantity = 2, OptionIDs = selected.ToList() };
var priced = (await service.PriceAsync([Line()])).Single();
Check(priced.Total == 2 * (product.Price + extra.Price), "Option pricing and quantity");
await Reject(() => service.PriceAsync([new() { ProductID = product.ProductID, Quantity = 0, OptionIDs = selected }]), "Zero quantity rejected");
await Reject(() => service.PriceAsync([new() { ProductID = product.ProductID, OptionIDs = [] }]), "Missing single choice rejected");
await Reject(() => service.PriceAsync([new() { ProductID = product.ProductID, OptionIDs = selected.Concat([selected[0]]).ToList() }]), "Duplicate option rejected");
await Reject(() => service.PriceAsync([new() { ProductID = product.ProductID, OptionIDs = selected.Concat([999999]).ToList() }]), "Foreign option rejected");
var extras = groups.First(g => g.MaxSelections > 1).ProductOptions;
await Reject(() => service.PriceAsync([new() { ProductID = product.ProductID, OptionIDs = selected.Where(id => id != extra.OptionID).Concat(extras.Select(o => o.OptionID)).ToList() }]), "More than 3 toppings rejected");
var slot = await db.TimeSlots.FirstAsync();
var date = new DateOnly(2030, 6, 15);
CheckoutModel Form() => new() { DeliveryDate = date, TimeSlotID = slot.TimeSlotID, DeliveryAddress = "Sample test address", Phone = "0123456789", SubmissionID = Guid.NewGuid() };
var tooSoon = Form(); tooSoon.DeliveryDate = clock.Today.AddDays(1);
await Reject(() => service.PlaceAsync(customer.CustomerID, [Line()], tooSoon), "Delivery notice enforced");
db.SlotCapacityOverrides.Add(new() { Date = date, TimeSlotID = slot.TimeSlotID, Capacity = 1 }); await db.SaveChangesAsync();
db.ChangeTracker.Clear();
var tasks = Enumerable.Range(0,8).Select(async _ => {
    await using var context = Context();
    try { return await new OrderService(context, clock).PlaceAsync(customer.CustomerID, [Line()], Form()); }
    catch (InvalidOperationException) { return null; }
}).ToArray();
var results = await Task.WhenAll(tasks);
Check(results.Count(o => o != null) == 1, "8 simultaneous submissions respect capacity 1");
var booked = results.Single(o => o != null)!;
db.ChangeTracker.Clear();
var snapshot = await db.PreOrders.Include(o => o.TimeSlot).Include(o => o.Products).ThenInclude(i => i.Options).SingleAsync(o => o.PreOrderID == booked.PreOrderID);
Check(snapshot.Products.Single().BasePrice == product.Price && snapshot.Products.Single().Options.Any(o => o.BasePrice == extra.Price), "Prices persisted as snapshots");
var repeat = Form(); repeat.SubmissionID = booked.SubmissionID;
var repeated = await service.PlaceAsync(customer.CustomerID, [Line()], repeat);
Check(repeated.PreOrderID == booked.PreOrderID, "Duplicate submission returns same order");
clock.Value = date.ToDateTime(slot.StartTime).AddHours(-48);
Check(!service.CanCancel(snapshot), "Cancellation blocked at exactly 48 hours");
await Reject(() => service.CancelAsync(booked.PreOrderID, customer.CustomerID), "48-hour cancellation enforced server-side");
clock.Value = date.ToDateTime(slot.StartTime).AddHours(-49);
await service.CancelAsync(booked.PreOrderID, customer.CustomerID);
db.ChangeTracker.Clear();
Check((await service.SlotsAsync(date)).Single(s => s.TimeSlotID == slot.TimeSlotID).OrdersTaken == 0, "Cancellation releases capacity");
var next = await service.PlaceAsync(customer.CustomerID, [Line()], Form());
Check(next.PreOrderID != booked.PreOrderID, "Freed place can be booked");
var defaultSlot = (await service.SlotsAsync(date.AddDays(1))).Single(s => s.TimeSlotID == slot.TimeSlotID);
Check(defaultSlot.Capacity == 5, "Default capacity applies without override");
Console.WriteLine("All workflow checks passed.");
void Check(bool valid, string message) { if (!valid) throw new Exception(message); Console.WriteLine("PASS " + message); }
async Task Reject(Func<Task> action, string message) { try { await action(); } catch (InvalidOperationException) { Console.WriteLine("PASS " + message); return; } throw new Exception(message); }
class FixedClock : ShopClock { public DateTime Value = new(2030,6,1,12,0,0); public override DateTime Now => Value; }
