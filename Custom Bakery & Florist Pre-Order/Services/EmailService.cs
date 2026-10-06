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

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(
            string recipientEmail,
            string subject,
            string text,
            CancellationToken cancellationToken = default)
        {
            var message = new MimeMessage();

            Console.WriteLine(recipientEmail);
            Console.WriteLine(subject);
            Console.WriteLine(text);
            Console.WriteLine(_configuration["Email:FromAddress"]);
            Console.WriteLine(_configuration["Email:Host"]);
            Console.WriteLine(_configuration.GetValue<int>("Email:Port"));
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
