using Custom_Bakery___Florist_Pre_Order.Models;
using Custom_Bakery___Florist_Pre_Order.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;

public static class ThumbnailChecks
{
    public static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aM9sAAAAASUVORK5CYII=");
    public static async Task RunAsync()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "thumbnail-checks-" + Guid.NewGuid().ToString("N"));
        var thumbnails = new ThumbnailService(new TestEnvironment { ContentRootPath = root });
        var cake = new Product { Category = new ProductCategory { CategoryName = "Cakes" } };
        var flowers = new Product { Category = new ProductCategory { CategoryName = "Bouquets" } };
        Check(thumbnails.ProductUrl(cake) == "/images/cake.svg", "Cake sample fallback");
        Check(thumbnails.ProductUrl(flowers) == "/images/bouquet.svg", "Bouquet sample fallback");
        Check(thumbnails.ProfileUrl(new Customer()) == "/images/profile.svg", "Profile sample fallback");
        cake.Thumbnail = new string('a',32) + ".png";
        Check(thumbnails.ProductUrl(cake) == "/images/cake.svg", "Missing file uses sample fallback");
        Check(thumbnails.Find("../../appsettings.json") == null, "Traversal path rejected");
        await Reject(() => thumbnails.SaveAsync(Form("<svg></svg>"u8.ToArray(), "picture.png", "image/png")), "Disguised SVG rejected");
        await Reject(() => thumbnails.SaveAsync(Form([], "picture.png", "image/png")), "Empty file rejected");
        await Reject(() => thumbnails.SaveAsync(Form(new byte[ThumbnailService.MaxBytes + 1], "large.png", "image/png")), "Oversize file rejected");
        var first = await thumbnails.SaveAsync(Form(Png, "../../picture.exe", "application/octet-stream"));
        Check(first.EndsWith(".png") && first.Length == 36, "Stored name and extension generated from actual content");
        Check(File.ReadAllBytes(thumbnails.Find(first)!).SequenceEqual(Png), "Uploaded bytes preserved");
        cake.Thumbnail = first;
        Check(thumbnails.ProductUrl(cake) == "/Media/Thumbnail/" + first, "Uploaded product URL used");
        var customer = new Customer { Thumbnail = first };
        Check(thumbnails.ProfileUrl(customer) == "/Media/Thumbnail/" + first, "Uploaded profile URL used");
        var second = await thumbnails.SaveAsync(Form(Png, "same-name.png", "image/png"));
        Check(first != second, "Repeated uploads get unique names");
        thumbnails.Delete(first);
        Check(thumbnails.Find(first) == null && thumbnails.Find(second) != null, "Replacement cleanup preserves other images");
        Check(thumbnails.ProfileUrl(customer) == "/images/profile.svg", "Removed profile uses sample fallback");
        thumbnails.Delete(second);
        Console.WriteLine("All thumbnail storage checks passed.");
    }
    static IFormFile Form(byte[] bytes, string name, string type) => new FormFile(new MemoryStream(bytes), 0, bytes.Length, "thumbnail", name) { Headers = new HeaderDictionary(), ContentType = type };
    static void Check(bool valid, string message) { if (!valid) throw new Exception(message); Console.WriteLine("PASS " + message); }
    static async Task Reject(Func<Task> action, string message) { try { await action(); } catch (InvalidOperationException) { Console.WriteLine("PASS " + message); return; } throw new Exception(message); }
    class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "ThumbnailChecks";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
