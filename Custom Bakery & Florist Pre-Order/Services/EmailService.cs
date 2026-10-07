using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Custom_Bakery___Florist_Pre_Order.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(
            string recipientEmail,
            string subject,
            string text,
            CancellationToken cancellationToken = default);
    }

    public sealed class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        public EmailService(IConfiguration configuration, IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _environment = environment;
        }

        public async Task SendEmailAsync(
            string recipientEmail,
            string subject,
            string text,
            CancellationToken cancellationToken = default)
        {
            if (_environment.IsDevelopment() && _configuration["Email:DeliveryMode"] == "File")
            {
                var directory = Path.Combine(_environment.ContentRootPath, "App_Data", "mail");
                Directory.CreateDirectory(directory);
                await File.WriteAllTextAsync(Path.Combine(directory, $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.txt"),
                    $"To: {recipientEmail}\nSubject: {subject}\n\n{text}", cancellationToken);
                return;
            }
            var message = new MimeMessage();

            message.From.Add(new MailboxAddress(
                _configuration["Email:FromName"],
                _configuration["Email:FromAddress"]));

            message.To.Add(MailboxAddress.Parse(recipientEmail));
            message.Subject = subject;
            message.Body = new TextPart("plain")
            {
                Text = text
            };

            using var smtp = new SmtpClient();

            await smtp.ConnectAsync(
                _configuration["Email:Host"],
                _configuration.GetValue<int>("Email:Port"),
                SecureSocketOptions.StartTls,
                cancellationToken);

            await smtp.AuthenticateAsync(
                Environment.GetEnvironmentVariable("SMTP_USERNAME") ?? _configuration["Email:Username"],
                Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? _configuration["Email:Password"],
                cancellationToken);

            await smtp.SendAsync(message, cancellationToken);
            await smtp.DisconnectAsync(true, cancellationToken);
        }
    }
}
