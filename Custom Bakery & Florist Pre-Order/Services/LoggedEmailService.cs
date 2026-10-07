using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Models;
namespace Custom_Bakery___Florist_Pre_Order.Services;
public class LoggedEmailService(EmailService sender, AppDbContext db, ILogger<LoggedEmailService> logger) : IEmailService
{
    public async Task SendEmailAsync(string recipientEmail, string subject, string text, CancellationToken cancellationToken = default)
    {
        var log = new EmailLog { Recipient = recipientEmail, Subject = subject, SentAt = DateTime.UtcNow };
        try { await sender.SendEmailAsync(recipientEmail, subject, text, cancellationToken); log.Success = true; }
        finally {
            try { db.EmailLogs.Add(log); await db.SaveChangesAsync(CancellationToken.None); }
            catch (Exception e) { logger.LogError(e, "Unable to save email delivery log."); }
        }
    }
}
