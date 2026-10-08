using Custom_Bakery___Florist_Pre_Order.Controllers;
using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Models;
using Custom_Bakery___Florist_Pre_Order.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
public static class CatalogDeletionChecks
{
    public static async Task RunAsync()
    {
        var connection=Environment.GetEnvironmentVariable("WORKFLOW_TEST_CONNECTION") ?? throw new Exception("Set WORKFLOW_TEST_CONNECTION.");
        if(!connection.Contains("ButterBloom_Codex_CatalogDelete_Test")) throw new Exception("Use an isolated ButterBloom_Codex_CatalogDelete_Test database.");
        await using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options);
        await db.Database.MigrateAsync();
        var service=new CatalogDeletionService(db,new OrderService(db,new ShopClock()),new ThumbnailService(new TestEnvironment()));
        var unusedSlot=new TimeSlot {Name="Unused slot",StartTime=new(13,0),EndTime=new(15,0),DefaultCapacity=5,IsActive=true};
        db.Add(unusedSlot); await db.SaveChangesAsync();
        db.SlotCapacityOverrides.Add(new(){TimeSlotID=unusedSlot.TimeSlotID,Date=new(2030,1,1),Capacity=2});
        await db.SaveChangesAsync();
        await service.DeleteAsync("slot",unusedSlot.TimeSlotID);
        Check(!await db.TimeSlots.AnyAsync(s=>s.TimeSlotID==unusedSlot.TimeSlotID) && !await db.SlotCapacityOverrides.AnyAsync(o=>o.TimeSlotID==unusedSlot.TimeSlotID),"Unused time slot and overrides deleted together");
        await Reject(()=>service.DeleteAsync("slot",int.MaxValue),"Missing time slot handled");
        var category=new ProductCategory {CategoryName="Deletion test"};
        db.Add(category); await db.SaveChangesAsync();
        var product=new Product {CategoryID=category.CategoryID,ProductName="Unused product",Price=10};
        var group=new ProductOptionGroup {CategoryID=category.CategoryID,GroupName="Optional extras",MinSelections=0,MaxSelections=3,
            ProductOptions=[new(){OptionName="First extra",Price=1},new(){OptionName="Second extra",Price=2}]};
        db.AddRange(product,group); await db.SaveChangesAsync();
        var first=group.ProductOptions.First().OptionID;
        var second=group.ProductOptions.Last().OptionID;
        await Reject(()=>service.DeleteAsync("category",category.CategoryID),"Nonempty category protected");
        await service.DeleteAsync("product",product.ProductID);
        Check(!await db.Products.AnyAsync(p=>p.ProductID==product.ProductID),"Unused product deleted");
        await service.DeleteAsync("option",first);
        Check(!await db.ProductOptions.AnyAsync(o=>o.OptionID==first) && await db.ProductOptions.AnyAsync(o=>o.OptionID==second),"Individual option deleted without removing siblings");
        await service.DeleteAsync("group",group.OptionGroupID);
        Check(!await db.ProductOptionGroups.AnyAsync(g=>g.OptionGroupID==group.OptionGroupID) && !await db.ProductOptions.AnyAsync(o=>o.OptionID==second),"Unused group and options deleted together");
        await service.DeleteAsync("category",category.CategoryID);
        Check(!await db.ProductCategories.AnyAsync(c=>c.CategoryID==category.CategoryID),"Empty category deleted");
        var historyCategory=new ProductCategory {CategoryName="History test"};
        db.Add(historyCategory); await db.SaveChangesAsync();
        var required=new ProductOptionGroup {CategoryID=historyCategory.CategoryID,GroupName="Size",MinSelections=1,MaxSelections=1,
            ProductOptions=[new(){OptionName="Small size",Price=0},new(){OptionName="Large size",Price=5}]};
        var historicalProduct=new Product {CategoryID=historyCategory.CategoryID,ProductName="Ordered product",Price=20};
        var customer=new Customer {CustomerName="deletion-"+Guid.NewGuid().ToString("N")[..8],Email=Guid.NewGuid()+"@example.test",PasswordHash="test",Status=Custom_Bakery___Florist_Pre_Order.Enums.UserStatus.Active};
        var slot=new TimeSlot {Name="Test slot",StartTime=new(9,0),EndTime=new(12,0),DefaultCapacity=5,IsActive=true};
        db.AddRange(required,historicalProduct,customer,slot); await db.SaveChangesAsync();
        var redundant=required.ProductOptions.Last().OptionID;
        var selected=required.ProductOptions.First().OptionID;
        await service.DeleteAsync("option",redundant);
        await Reject(()=>service.DeleteAsync("option",selected),"Last required choice protected");
        var order=new PreOrder {CustomerID=customer.CustomerID,TimeSlotID=slot.TimeSlotID,DeliveryDate=new(2030,1,1),OrderDate=DateTime.Now,
            DeliveryAddress="Test address",Phone="0123456789",SubmissionID=Guid.NewGuid(),Products=[new(){ProductID=historicalProduct.ProductID,ProductName="Ordered product snapshot",BasePrice=20,Quantity=1,
                Options=[new(){OptionID=selected,OptionName="Small size snapshot",BasePrice=0}]}]};
        db.Add(order); await db.SaveChangesAsync();
        await Reject(()=>service.DeleteAsync("slot",slot.TimeSlotID),"Booked time slot protected");
        order.Status=Custom_Bakery___Florist_Pre_Order.Enums.DeliveryStatus.Cancelled;
        await db.SaveChangesAsync();
        await Reject(()=>service.DeleteAsync("slot",slot.TimeSlotID),"Time slot with cancelled order history protected");
        await Reject(()=>service.DeleteAsync("product",historicalProduct.ProductID),"Ordered product protected");
        await Reject(()=>service.DeleteAsync("option",selected),"Ordered option protected");
        await Reject(()=>service.DeleteAsync("group",required.OptionGroupID),"Group with historical options protected");
        Check(await db.PreOrders.AnyAsync(o=>o.PreOrderID==order.PreOrderID) && await db.PreOrderItemOptions.AnyAsync(o=>o.OptionID==selected),"Order history preserved");
        await Reject(()=>service.DeleteAsync("product",int.MaxValue),"Missing item handled");
        Check(typeof(AdminController).GetCustomAttributes(typeof(AuthorizeAttribute),true).Cast<AuthorizeAttribute>().Any(a=>a.Roles=="Admin"),"Delete actions require admin role");
        foreach(var action in new[]{"DeleteProduct","DeleteCategory","DeleteGroup","DeleteOption","DeleteSlot"})
            Check(typeof(AdminController).GetMethod(action)!.GetCustomAttributes(typeof(HttpPostAttribute),true).Length==1,action+" accepts POST only");
        Console.WriteLine("All catalog deletion checks passed.");
    }
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
    static async Task Reject(Func<Task> action,string message){try{await action();}catch(InvalidOperationException){Console.WriteLine("PASS "+message);return;}throw new Exception(message);}
    class TestEnvironment:IWebHostEnvironment
    {
        public string ApplicationName {get;set;}="DeletionChecks";
        public string EnvironmentName {get;set;}="Development";
        public string ContentRootPath {get;set;}=AppContext.BaseDirectory;
        public string WebRootPath {get;set;}=AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider {get;set;}=new NullFileProvider();
        public IFileProvider WebRootFileProvider {get;set;}=new NullFileProvider();
    }
}
