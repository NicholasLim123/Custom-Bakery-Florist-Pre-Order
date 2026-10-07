using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Models;
using Custom_Bakery___Florist_Pre_Order.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
public static class ThumbnailHttpChecks
{
    public static async Task RunAsync(string configPath)
    {
        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(configPath));
        var config = json.RootElement;
        var connection = config.GetProperty("ConnectionStrings").GetProperty("DefaultConnection").GetString()!;
        if (!connection.Contains("ButterBloom_Codex_Thumbnail_Test", StringComparison.Ordinal)) throw new Exception("Use the isolated thumbnail test database.");
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options);
        var customer = new Customer { CustomerName = "thumbnail-" + Guid.NewGuid().ToString("N")[..8], Email = Guid.NewGuid()+"@example.test", PasswordHash="", Status=UserStatus.Active };
        var password = "Thumbnail-Test-2026!";
        customer.PasswordHash = new PasswordHasher<Customer>().HashPassword(customer,password);
        db.Add(customer); await db.SaveChangesAsync();
        using var client = Client();
        using var admin = Client();
        using var anonymous = Client();
        await Login(client,"/User/Login",new() { ["User"]=customer.CustomerName, ["Password"]=password });
        var result = await Upload(client,"/User/Home","/User/UpdateThumbnail",new() { ["CustomerID"]="999999" }, ThumbnailChecks.Png);
        Check(result.StatusCode==HttpStatusCode.Redirect,"Customer upload accepted");
        await db.Entry(customer).ReloadAsync();
        var profileName = customer.Thumbnail!;
        Check(!string.IsNullOrEmpty(profileName),"Authenticated customer thumbnail saved");
        var home = await client.GetStringAsync("/User/Home");
        Check(home.Contains("/Media/Thumbnail/"+profileName),"Profile displays uploaded image");
        var image = await client.GetAsync("/Media/Thumbnail/"+profileName);
        Check(image.Content.Headers.ContentType?.MediaType=="image/png" && (await image.Content.ReadAsByteArrayAsync()).SequenceEqual(ThumbnailChecks.Png),"Uploaded image served with raster content type");
        Check(image.Headers.GetValues("X-Content-Type-Options").Single()=="nosniff","Image response prevents content sniffing");
        await Upload(client,"/User/Home","/User/UpdateThumbnail",new(), "<svg></svg>"u8.ToArray());
        await db.Entry(customer).ReloadAsync();
        Check(customer.Thumbnail==profileName,"Invalid upload preserves profile picture");
        await Upload(client,"/User/Home","/User/UpdateThumbnail",new() { ["removeThumbnail"]="true" },null);
        await db.Entry(customer).ReloadAsync();
        Check(customer.Thumbnail==null && (await client.GetAsync("/Media/Thumbnail/"+profileName)).StatusCode==HttpStatusCode.NotFound,"Profile removal cleans stored image");
        await Login(admin,"/Admin/Login",new() {
            ["adminName"]=config.GetProperty("AdminBootstrap").GetProperty("Name").GetString()!,
            ["password"]=config.GetProperty("AdminBootstrap").GetProperty("Password").GetString()!
        });
        var product = await db.Products.Include(p=>p.Category).OrderBy(p=>p.ProductID).FirstAsync();
        Dictionary<string,string> Fields() => new() {
            ["productID"]=product.ProductID.ToString(), ["categoryID"]=product.CategoryID.ToString(),
            ["productName"]=product.ProductName, ["price"]=product.Price.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["description"]=product.Description, ["isActive"]="true"
        };
        result=await Upload(admin,"/Admin/EditProduct/"+product.ProductID,"/Admin/EditProduct",Fields(),ThumbnailChecks.Png);
        Check(result.StatusCode==HttpStatusCode.Redirect,"Admin product upload accepted");
        await db.Entry(product).ReloadAsync();
        var productName=product.Thumbnail!;
        Check(!string.IsNullOrEmpty(productName),"Product thumbnail persisted");
        Check((await anonymous.GetStringAsync("/Shop")).Contains("/Media/Thumbnail/"+productName),"Collection uses uploaded product thumbnail");
        Check((await anonymous.GetStringAsync("/Shop/Customize/"+product.ProductID)).Contains("/Media/Thumbnail/"+productName),"Customization uses uploaded product thumbnail");
        await Upload(admin,"/Admin/EditProduct/"+product.ProductID,"/Admin/EditProduct",Fields(),null);
        await db.Entry(product).ReloadAsync();
        Check(product.Thumbnail==productName,"Editing product without upload preserves thumbnail");
        await Upload(admin,"/Admin/EditProduct/"+product.ProductID,"/Admin/EditProduct",Fields(),"<svg></svg>"u8.ToArray());
        await db.Entry(product).ReloadAsync();
        Check(product.Thumbnail==productName,"Invalid product upload preserves thumbnail");
        var groups=await db.ProductOptionGroups.Include(g=>g.ProductOptions).Where(g=>g.CategoryID==product.CategoryID && g.MinSelections>0).ToListAsync();
        var customize=await client.GetStringAsync("/Shop/Customize/"+product.ProductID);
        var fields=new List<KeyValuePair<string,string>> {
            new("__RequestVerificationToken",Token(customize)), new("ProductID",product.ProductID.ToString()), new("Quantity","1")
        };
        fields.AddRange(groups.Select(g=>new KeyValuePair<string,string>("OptionIDs",g.ProductOptions.First().OptionID.ToString())));
        await client.PostAsync("/Shop/Add",new FormUrlEncodedContent(fields));
        Check((await client.GetStringAsync("/Shop/Cart")).Contains("/Media/Thumbnail/"+productName),"Basket uses uploaded product thumbnail");
        product.Thumbnail=new string('b',32)+".png"; await db.SaveChangesAsync();
        Check(!(await anonymous.GetStringAsync("/Shop")).Contains("/Media/Thumbnail/"+product.Thumbnail),"Missing product file uses sample image");
        product.Thumbnail=productName; await db.SaveChangesAsync();
        var remove=Fields(); remove["removeThumbnail"]="true";
        await Upload(admin,"/Admin/EditProduct/"+product.ProductID,"/Admin/EditProduct",remove,null);
        await db.Entry(product).ReloadAsync();
        Check(product.Thumbnail==null && (await anonymous.GetAsync("/Media/Thumbnail/"+productName)).StatusCode==HttpStatusCode.NotFound,"Product removal cleans stored image");
        Check((await client.PostAsync("/Admin/EditProduct",new FormUrlEncodedContent(Fields()))).StatusCode==HttpStatusCode.Redirect,"Customer blocked from product editor");
        Check((await anonymous.PostAsync("/User/UpdateThumbnail",new StringContent(""))).StatusCode==HttpStatusCode.Redirect,"Anonymous profile editing blocked");
        Check((await anonymous.GetAsync("/Media/Thumbnail/not-an-image")).StatusCode==HttpStatusCode.NotFound,"Invalid image names unavailable");
        Console.WriteLine("All thumbnail HTTP checks passed.");
    }
    static HttpClient Client()=>new(new HttpClientHandler { CookieContainer=new(), AllowAutoRedirect=false }) { BaseAddress=new("http://localhost:5190") };
    static string Token(string html)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
    static async Task Login(HttpClient client,string page,Dictionary<string,string> fields)
    {
        fields["__RequestVerificationToken"]=Token(await client.GetStringAsync(page));
        Check((await client.PostAsync(page,new FormUrlEncodedContent(fields))).StatusCode==HttpStatusCode.Redirect,"Login succeeded: "+page);
    }
    static async Task<HttpResponseMessage> Upload(HttpClient client,string page,string action,Dictionary<string,string> fields,byte[]? bytes)
    {
        using var multipart=new MultipartFormDataContent();
        multipart.Add(new StringContent(Token(await client.GetStringAsync(page))),"__RequestVerificationToken");
        foreach(var (name,value) in fields) multipart.Add(new StringContent(value),name);
        if(bytes!=null) { var image=new ByteArrayContent(bytes); image.Headers.ContentType=new("image/png"); multipart.Add(image,"thumbnail","sample.png"); }
        return await client.PostAsync(action,multipart);
    }
    static void Check(bool valid,string message) { if(!valid) throw new Exception(message); Console.WriteLine("PASS "+message); }
}
