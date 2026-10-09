using Custom_Bakery___Florist_Pre_Order.Services;
using Microsoft.AspNetCore.Mvc;
namespace Custom_Bakery___Florist_Pre_Order.Controllers;

public class MediaController(ThumbnailService thumbnails) : Controller
{
    [HttpGet("/Media/Thumbnail/{name}")]
    public IActionResult Thumbnail(string name)
    {
        var path = thumbnails.Find(name);
        if (path == null) return NotFound();
        var contentType = Path.GetExtension(path) switch { ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", _ => "image/webp" };
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        // Open first to avoid returning a stale path while another request replaces an image.
        try { return File(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete), contentType); }
        catch (FileNotFoundException) { return NotFound(); }
    }
}
