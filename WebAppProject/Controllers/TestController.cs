using Microsoft.AspNetCore.Mvc;
using WebAppProject.Services;

namespace WebAppProject.Controllers
{
    public class TestController : Controller
    {
        private readonly IEmailService _emailService;

        public TestController(IEmailService emailService)
        {
            _emailService = emailService;
        }

        public async Task<IActionResult> SendTestEmail()
        {
            try
            {
                await _emailService.SendEmailAsync(
                    "nuevataclob@gmail.com", // replace with your email
                    "Test Email from POS",
                    "Hello! This is a test email to verify SendGrid is working."
                );

                return Content("Test email sent! Check your inbox (and spam folder).");
            }
            catch (Exception ex)
            {
                return Content($"Email failed: {ex.Message}");
            }
        }
    }
}
