namespace Custom_Bakery___Florist_Pre_Order.Services;
public class ShopClock
{
    public virtual DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Kuala_Lumpur"));
    public DateOnly Today => DateOnly.FromDateTime(Now);
}
