using System.Text.RegularExpressions;
using Custom_Bakery___Florist_Pre_Order.Models;
namespace Custom_Bakery___Florist_Pre_Order.Services;

public class ThumbnailService(IWebHostEnvironment environment)
{
    public const int MaxBytes = 2 * 1024 * 1024;
    private string DirectoryPath => Path.Combine(environment.ContentRootPath, "App_Data", "thumbnails");
    private static readonly Regex SafeName = new(@"\A[a-f0-9]{32}\.(png|jpg|webp)\z", RegexOptions.CultureInvariant);

    public string ProductFallback(Product product) =>
        product.Category?.CategoryName.Contains("Cake", StringComparison.OrdinalIgnoreCase) == true
            ? "/images/cake.svg" : "/images/bouquet.svg";
    public string ProductUrl(Product product) => Url(product.Thumbnail, ProductFallback(product));
    public string ProfileUrl(Customer customer) => Url(customer.Thumbnail, "/images/profile.svg");
    private string Url(string? name, string fallback) => Find(name) != null ? "/Media/Thumbnail/" + name : fallback;
    public string? Find(string? name)
    {
        if (name == null || !SafeName.IsMatch(name)) return null;
        var path = Path.Combine(DirectoryPath, name);
        return File.Exists(path) ? path : null;
    }
    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0 || file.Length > MaxBytes)
            throw new InvalidOperationException("Choose a PNG, JPEG, or WebP image up to 2 MB.");
        await using var source = file.OpenReadStream();
        using var memory = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memory.Length + read > MaxBytes) throw new InvalidOperationException("The image must be 2 MB or smaller.");
            await memory.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
        var bytes = memory.ToArray();
        var extension = DetectExtension(bytes) ?? throw new InvalidOperationException("Choose a PNG, JPEG, or WebP image. SVG and other file types are not supported.");
        Directory.CreateDirectory(DirectoryPath);
        var name = Guid.NewGuid().ToString("N") + extension;
        await File.WriteAllBytesAsync(Path.Combine(DirectoryPath, name), bytes, cancellationToken);
        return name;
    }
    private static string? DetectExtension(byte[] bytes)
    {
        if (bytes.Length >= 24 && bytes.AsSpan(0,8).SequenceEqual(new byte[] { 137,80,78,71,13,10,26,10 })
            && bytes.AsSpan(12,4).SequenceEqual("IHDR"u8)) return ".png";
        if (bytes.Length >= 4 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255 && bytes[^2] == 255 && bytes[^1] == 217) return ".jpg";
        if (bytes.Length >= 16 && bytes.AsSpan(0,4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8,4).SequenceEqual("WEBP"u8)
            && (bytes.AsSpan(12,4).SequenceEqual("VP8 "u8) || bytes.AsSpan(12,4).SequenceEqual("VP8L"u8) || bytes.AsSpan(12,4).SequenceEqual("VP8X"u8))) return ".webp";
        return null;
    }
    public void Delete(string? name)
    {
        var path = Find(name);
        if (path != null) File.Delete(path);
    }
}
