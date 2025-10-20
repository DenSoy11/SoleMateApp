namespace WebAppProject.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string Subject, string body);
    }
}
