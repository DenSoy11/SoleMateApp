using System.Security.Cryptography.X509Certificates;
using Azure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;
using WebAppProject.Services;
using WebAppProject.ViewModels;

namespace WebAppProject.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<AppUser> signInManager;
        private readonly UserManager<AppUser> userManager;
        private readonly IEmailService emailService;
        private readonly AppDbContext _context;

        public AccountController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager, IEmailService emailService, AppDbContext context)
        {
            this.signInManager = signInManager;
            this.userManager = userManager;
            this.emailService = emailService;
            _context = context;
        }

        public IActionResult Login()
        {
            return View();
        }


        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await userManager.FindByEmailAsync(model.Email);

                if (user == null)
                {
                    ModelState.AddModelError("", "Email or password is incorrect.");
                    return View(model);
                }

                
                var result = await signInManager.PasswordSignInAsync(
                    user,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: true
                );

                if (result.Succeeded)
                {
                    
                    var audit = new AuditLog
                    {
                        UserId = user.Id,
                        Action = "LoginSuccess",
                        TableName = "AspNetUsers",
                        RecordId = user.Id,
                        OldValues = "",
                        NewValues = "",
                        Timestamp = DateTime.UtcNow,
                        IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
                    };

                    _context.AuditLogs.Add(audit);
                    await _context.SaveChangesAsync();

                    return RedirectToAction("Index", "Home");
                }
                else if (result.IsLockedOut)
                {
                    
                    var audit = new AuditLog
                    {
                        UserId = user.Id,
                        Action = "AccountLocked",
                        TableName = "AspNetUsers",
                        RecordId = user.Id,
                        OldValues = $"Email: {user.Email}",
                        Timestamp = DateTime.UtcNow,
                        IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
                    };

                    _context.AuditLogs.Add(audit);
                    await _context.SaveChangesAsync();

                    ModelState.AddModelError("", "Your account is locked due to too many failed login attempts. Please try again in 1 minute.");
                    return View(model);
                }
                else
                {
                    
                    var audit = new AuditLog
                    {
                        UserId = user.Id,
                        Action = "LoginFailed",
                        TableName = "AspNetUsers",
                        RecordId = user.Id,
                        OldValues = $"Attempted Email: {user.Email}",
                        Timestamp = DateTime.UtcNow,
                        IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
                    };

                    _context.AuditLogs.Add(audit);
                    await _context.SaveChangesAsync();

                    
                    int maxAttempts = 5;
                    int failedAttempts = await userManager.GetAccessFailedCountAsync(user);
                    int attemptsLeft = maxAttempts - failedAttempts;

                    if (attemptsLeft > 0)
                    {
                        ModelState.AddModelError("", $"Invalid login. You have {attemptsLeft} more attempt(s) before your account is locked.");
                    }
                    else
                    {
                        
                        ModelState.AddModelError("", "Your account is locked due to too many failed login attempts. Please try again later.");
                    }

                    return View(model);
                }
            }

            return View(model);
        }



        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var tempUser = new AppUser { UserName = model.Email, Email = model.Email };

                foreach (var validator in userManager.PasswordValidators)
                {
                    var result = await validator.ValidateAsync(userManager, tempUser, model.Password);
                    if (!result.Succeeded)
                    {
                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError("", error.Description);
                        }
                        return View(model);
                    }
                }

                var pendingAccount = new PendingAccount
                {
                    FullName = model.Name,
                    Email = model.Email,
                    Username = model.Email,
                    Password = model.Password,
                    RoleRequested = model.RoleRequested
                };

                _context.PendingAccounts.Add(pendingAccount);
                await _context.SaveChangesAsync();

                var audit = new AuditLog
                {
                    UserId = pendingAccount.Email,
                    Action = "RegisterPending",
                    TableName = "PendingAccounts",
                    RecordId = pendingAccount.Id.ToString(),
                    OldValues = "",
                    NewValues = $"FullName: {pendingAccount.FullName}, Email: {pendingAccount.Email}, RoleRequested: {pendingAccount.RoleRequested}",
                    Timestamp = DateTime.UtcNow,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
                };

                _context.AuditLogs.Add(audit);
                await _context.SaveChangesAsync();

                
                ViewBag.SuccessMessage = "Registration successful! Please wait and check your email for confirmation.";
                return View(); 
            }

            return View(model);
        }


        public IActionResult VerifyEmail()
        {
            return View();
        }


        [HttpPost]
        public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
        {
            if (ModelState.IsValid)
            {
                return View(model);
            }
            var user = await userManager.FindByEmailAsync(model.Email);
            if(user == null) 
            {
                ModelState.AddModelError("", "User not found!");
                return View(model);
            }
            var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var resetlink = Url.Action("ChangePassword", "Account", new {email = model.Email, token = resetToken}, Request.Scheme);

            var subject = "Reset Password";
            var body = $"Please reset your password by clicking here: <a href='{resetlink}'>Reset Password</a>";

            await  emailService.SendEmailAsync(model.Email,subject,body);

            return RedirectToAction("EmailSent", "Account");

        }

        [HttpGet]
        public IActionResult ChangePassword(string email,string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            {
                return RedirectToAction("VerifyEmail", "Account");
            }

            var model = new ChangePasswordViewModel
            {
                Email = email,
                Token = token
            };

            return View(model); 
             
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) 
            {
                ModelState.AddModelError("", "Something went wrong. try again");
                return View(model);
            }
            
            var user = await userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "User not found!");
                return View(model);
            }

            var resetResult = await userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);

            if(!resetResult.Succeeded)
            {
                foreach(var error in resetResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                
            }
            else
            {
                return RedirectToAction("Login", "Account"); 
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult EmailSent()
        {
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            var userId = User?.Identity?.Name ?? "Unknown";

            var audit = new AuditLog
            {
                UserId = userId,
                Action = "Logout",
                TableName = "AspNetUsers",
                RecordId = userId,
                OldValues = "",
                NewValues = "",
                Timestamp = DateTime.UtcNow,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
            };

            _context.AuditLogs.Add(audit);
            await _context.SaveChangesAsync();

            await signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }


    }
}
