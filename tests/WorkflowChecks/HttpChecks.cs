using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
public static class HttpChecks
{
    public static async Task RunAsync(string configPath)
    {
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(configPath));
        var config = document.RootElement;
        var connection = config.GetProperty("ConnectionStrings").GetProperty("DefaultConnection").GetString()!;
        if (!connection.Contains("ButterBloom_Codex_", StringComparison.Ordinal)) throw new Exception("HTTP checks require the isolated Codex demo database.");
        using var admin = new HttpClient(new HttpClientHandler { CookieContainer = new(), AllowAutoRedirect = false }) { BaseAddress = new("http://localhost:5188") };
        using var customer = new HttpClient(new HttpClientHandler { CookieContainer = new(), AllowAutoRedirect = false }) { BaseAddress = admin.BaseAddress };
        using var anonymous = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = admin.BaseAddress };
        Check((await anonymous.GetAsync("/Admin/Index")).StatusCode == HttpStatusCode.Redirect, "Anonymous admin access blocked");
        Check((await anonymous.PostAsync("/Shop/Add", new FormUrlEncodedContent(new Dictionary<string,string> { ["ProductID"]="1" }))).StatusCode == HttpStatusCode.BadRequest, "CSRF protection enforced");
        await Login(admin, "/Admin/Login", new() { ["adminName"]=config.GetProperty("AdminBootstrap").GetProperty("Name").GetString()!, ["password"]=config.GetProperty("AdminBootstrap").GetProperty("Password").GetString()! });
        foreach(var path in new[] { "/Admin/Index", "/Admin/ProductStuff", "/Admin/EditProduct", "/Admin/DeliveryStuff", "/Admin/CustomerStuff", "/Admin/Orders" })
        { var response = await admin.GetAsync(path); Check(response.StatusCode == HttpStatusCode.OK, path + " renders"); }
        var delivery = await admin.GetStringAsync("/Admin/DeliveryStuff?date=2026-10-12");
        var token = Token(delivery);
        var result = await admin.PostAsync("/Admin/SaveCapacity", new FormUrlEncodedContent(new Dictionary<string,string> {
            ["__RequestVerificationToken"]=token, ["timeSlotID"]="1", ["date"]="2026-10-12", ["capacity"]="0"
        }));
        Check(result.StatusCode == HttpStatusCode.Redirect, "Capacity change returns to delivery manager");
        Check((await admin.GetStringAsync(result.Headers.Location!)).Contains("Capacity cannot be below existing bookings."), "Capacity reduction below booked orders rejected");
        await Login(customer, "/User/Login", new() { ["User"]="previewcustomer", ["Password"]="Demo-Customer-2026!" });
        Check((await customer.GetAsync("/Admin/Orders")).StatusCode == HttpStatusCode.Redirect, "Customer cannot access manager orders");
        var order = await customer.GetStringAsync("/Shop/Details/1");
        Check(!order.Contains(".ToString"), "Order prices formatted correctly");
        Check((await customer.GetAsync("/Shop/Details/999999")).StatusCode == HttpStatusCode.NotFound, "Unknown order inaccessible");
        Console.WriteLine("All HTTP checks passed.");
    }
    static string Token(string html) => WebUtility.HtmlDecode(Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
    static async Task Login(HttpClient client, string path, Dictionary<string,string> form)
    {
        form["__RequestVerificationToken"] = Token(await client.GetStringAsync(path));
        var result = await client.PostAsync(path, new FormUrlEncodedContent(form));
        Check(result.StatusCode == HttpStatusCode.Redirect, path + " successful");
    }
    static void Check(bool success, string message) { if(!success) throw new Exception(message); Console.WriteLine("PASS " + message); }
}
