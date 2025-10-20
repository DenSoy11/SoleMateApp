using SendGrid;
using SendGrid.Helpers.Mail;
using System.Threading.Tasks;
using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace WebAppProject.Services
{
    public class EmailSettings
    {
        public string ApiKey { get; set; }
        public string FromEmail { get; set; }
        public string FromName { get; set; }
    }


    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;

        public EmailService(IOptions<EmailSettings> emailSettings)
        {
            _emailSettings = emailSettings.Value;

            // Debug to confirm key loaded
            Console.WriteLine($"[DEBUG] API Key length: {_emailSettings.ApiKey?.Length}");
            Console.WriteLine($"[DEBUG] FromEmail: {_emailSettings.FromEmail}");
        }



        public async Task SendEmailAsync(string toEmail, string subject, string message)
        {
            var client = new SendGridClient(_emailSettings.ApiKey);
            var from = new EmailAddress(_emailSettings.FromEmail, _emailSettings.FromName);
            var to = new EmailAddress(toEmail);

            // Plain text fallback = strip HTML tags (or just use message if you prefer plain only)
            var plainTextContent = System.Text.RegularExpressions.Regex.Replace(message, "<.*?>", string.Empty);

            var msg = MailHelper.CreateSingleEmail(from, to, subject, plainTextContent, message);

            var response = await client.SendEmailAsync(msg);

            if (response.StatusCode != HttpStatusCode.Accepted)
            {
                var errorBody = await response.Body.ReadAsStringAsync();
                throw new Exception($"SendGrid failed: {response.StatusCode} - {errorBody}");
            }
        }


    }
}
