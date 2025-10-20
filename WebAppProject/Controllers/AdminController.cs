using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;
using WebAppProject.Services;
using WebAppProject.ViewModels;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AppDbContext _context;
        private readonly IEmailService? _emailService;
        

        public AdminController(UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager, AppDbContext context, IEmailService emailService)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _emailService = emailService;
        }

        public IActionResult PendingAccounts()
        {
            var pending = _context.PendingAccounts
                                  .Where(p => p.Status == "Pending")
                                  .ToList();
            return View(pending);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var pending = await _context.PendingAccounts.FindAsync(id);
            if (pending == null)
                return NotFound();

            var user = new AppUser
            {
                UserName = pending.Email, // Use Email as username
                Email = pending.Email,
                FullName = pending.FullName
            };

            // Create user with hashed password
            var result = await _userManager.CreateAsync(user, pending.Password);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
                return RedirectToAction("PendingAccounts");
            }

            // Assign role
            var validRoles = new List<string> { "Admin", "Sales Staff", "Inventory Staff", "HR" };
            var roleToAssign = validRoles.Contains(pending.RoleRequested)
                ? pending.RoleRequested
                : "Sales Staff";
            await _userManager.AddToRoleAsync(user, roleToAssign);

            // Add employee record
            var employee = new Employee
            {
                UserId = user.Id,
                DateHired = DateTime.Now,
                IsActive = true,
                ContactNumber = "N/A"
            };
            _context.Employees.Add(employee);

            // Remove from pending accounts
            _context.PendingAccounts.Remove(pending);
            await _context.SaveChangesAsync();

            // ✅ Audit log for approval
            var audit = new AuditLog
            {
                UserId = user.Id,
                Action = "ApprovedPendingAccount",
                TableName = "PendingAccounts",
                RecordId = pending.Id.ToString(),
                OldValues = "",
                NewValues = $"Account approved for Email: {pending.Email}",
                Timestamp = DateTime.UtcNow,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
            };
            _context.AuditLogs.Add(audit);
            await _context.SaveChangesAsync();

            // ✅ Send email notification (with error handling)
            var emailBody = $@"
        <h3>Hello {user.FullName},</h3>
        <p>Your account has been approved by the admin ✅</p>
        <p>You can now <a href='{Url.Action("Login", "Account", null, Request.Scheme)}'>login</a> using your credentials.</p>
        <br/>
        <p>Thank you,<br/>My POS Store Team</p>
    ";

            try
            {
                await _emailService.SendEmailAsync(user.Email, "Account Approved", emailBody);
            }
            catch (Exception ex)
            {
                // Log email failure in audit log but don’t block workflow
                _context.AuditLogs.Add(new AuditLog
                {
                    UserId = user.Id,
                    Action = "EmailFailed",
                    TableName = "PendingAccounts",
                    RecordId = pending.Id.ToString(),
                    OldValues = "",
                    NewValues = ex.Message,
                    Timestamp = DateTime.UtcNow,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
                });
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = $"Account for {pending.FullName} approved and added to Employees ✅";
            return RedirectToAction("PendingAccounts");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var pending = await _context.PendingAccounts.FindAsync(id);
            if (pending != null)
            {
                _context.PendingAccounts.Remove(pending);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("PendingAccounts");
        }

        

        public IActionResult Employees()
        {
            var employees = _context.Employees
                                    .Include(e => e.User) // include AppUser info
                                    .ToList();
            return View(employees);
        }

        public async Task<IActionResult> PendingOrders()
        {
            var orders = await _context.PendingOrders.Where(o => !o.IsApproved).ToListAsync();
            return View(orders);
        }

        public async Task<IActionResult> ApproveOrder(int id)
        {
            var order = await _context.PendingOrders.FindAsync(id);
            if (order == null) return NotFound();

            if (order.IsApproved)
            {
                TempData["Message"] = $"Order #{order.Id} is already approved.";
                return RedirectToAction("PendingOrders");
            }

            
            var cart = System.Text.Json.JsonSerializer.Deserialize<List<CartItem>>(order.CartJson);

           
            var sale = new Sale
            {
                Date = DateTime.Now,
                TotalAmount = cart.Sum(c => c.Price * c.Quantity),
                SaleItems = new List<SaleItem>()
            };

            foreach (var item in cart)
            {
              
                var product = await _context.Products.FindAsync(item.ProductId);
                if (product != null)
                {
                    if (product.Stock < item.Quantity)
                    {
                        TempData["Error"] = $"Not enough stock for {product.Name}.";
                        return RedirectToAction("PendingOrders");
                    }

                    product.Stock -= item.Quantity; 
                }

                
                sale.SaleItems.Add(new SaleItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = item.Price,
                    SubTotal = item.Price * item.Quantity
                });
            }

           
            _context.Sales.Add(sale);
            order.IsApproved = true;
            await _context.SaveChangesAsync();

            
            string pickupEmail = $@"
        <h2>Hi {order.CustomerName},</h2>
        <p>Your order <b>#{order.Id}</b> has been <b>approved</b> ✅</p>
        <p><b>Status:</b> Your order is now ready for pickup at our store.</p>
        <p>Total Amount: ₱{sale.TotalAmount:N2}</p>
        <br/>
        <p><i>Thank you for shopping with My POS Store!</i></p>
    ";

            await _emailService.SendEmailAsync(order.CustomerEmail, "Order Ready for Pickup", pickupEmail);

            return RedirectToAction("PendingOrders");
        }

        public async Task<IActionResult> RejectOrder(int id)
        {
            var order = await _context.PendingOrders.FindAsync(id);
            if (order == null) return NotFound();

            _context.PendingOrders.Remove(order);
            await _context.SaveChangesAsync();

            // ✅ Send rejection email to customer
            try
            {
                string rejectEmailBody = $@"
            <h2>Hi {order.CustomerName},</h2>
            <p>We're sorry to inform you that your order <b>#{order.Id}</b> has been <b>rejected</b> ❌</p>
            <p>If you believe this was a mistake or have any questions, please contact our support team.</p>
            <br/>
            <p><i>Thank you for understanding.</i></p>
            <p><b>My POS Store Team</b></p>
        ";

                await _emailService.SendEmailAsync(order.CustomerEmail, "Order Rejected", rejectEmailBody);
            }
            catch (Exception ex)
            {
                
                _context.AuditLogs.Add(new AuditLog
                {
                    UserId = User.Identity?.Name ?? "System",
                    Action = "EmailFailed",
                    TableName = "PendingOrders",
                    RecordId = order.Id.ToString(),
                    OldValues = "",
                    NewValues = ex.Message,
                    Timestamp = DateTime.UtcNow,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
                });
                await _context.SaveChangesAsync();
            }

            TempData["Message"] = $"Order #{order.Id} has been rejected and the customer was notified.";
            return RedirectToAction("PendingOrders");
        }
    }
}
