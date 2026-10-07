namespace Custom_Bakery___Florist_Pre_Order.Models;
public class EmailLog
{
    public int ID { get; set; }
    public string Recipient { get; set; } = "";
    public string Subject { get; set; } = "";
    public DateTime SentAt { get; set; }
    public bool Success { get; set; }
}
