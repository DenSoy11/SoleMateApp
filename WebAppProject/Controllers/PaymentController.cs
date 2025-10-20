using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAppProject.Data;
using WebAppProject.Models;
using WebAppProject.Services;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly PayMongoService _payMongo;
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;

        public PaymentController(PayMongoService payMongo, AppDbContext context, IEmailService emailService)
        {
            _payMongo = payMongo;
            _context = context;
            _emailService = emailService;
        }

        /// <summary>
        /// Creates a PayMongo Checkout session for a PendingOrder
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Checkout(int orderId)
        {
            var order = await _context.PendingOrders.FindAsync(orderId);
            if (order == null) return NotFound();

            if (order.IsPaid)
            {
                TempData["Message"] = $"Order #{order.Id} is already paid.";
                return RedirectToAction("Shop", "Pos");
            }

            decimal total = GetOrderTotal(order.CartJson);

            try
            {
                // ✅ Create PayMongo checkout session using your service
                var (checkoutUrl, reference) = await _payMongo.CreateCheckoutSession(
                    amount: total,
                    email: order.CustomerEmail,
                    successUrl: Url.Action("Success", "Payment", new { orderId }, Request.Scheme),
                    cancelUrl: Url.Action("Cancel", "Payment", new { orderId }, Request.Scheme)
                );

                // ✅ Save PayMongo reference in PendingOrder (add this property to your model)
                order.PayMongoReference = reference;
                await _context.SaveChangesAsync();

                // ✅ Redirect user to the PayMongo checkout page
                return Redirect(checkoutUrl);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Payment setup failed: {ex.Message}";
                return RedirectToAction("Shop", "Pos");
            }
        }


        [HttpGet]
        public async Task<IActionResult> Success(int orderId)
        {
            var order = await _context.PendingOrders.FindAsync(orderId);
            if (order == null) return NotFound();

            order.IsPaid = true;
            await _context.SaveChangesAsync();

            // Notify customer
            await _emailService.SendEmailAsync(order.CustomerEmail,
                "Payment Successful",
                $@"
                <h2>Hi {order.CustomerName},</h2>
                <p>Your payment for order <b>#{order.Id}</b> was successful ✅</p>
                <p>Please wait for admin approval. You will receive another email once your order is ready for pickup.</p>
                <br/>
                <p><i>Thank you for shopping with My POS Store!</i></p>
                ");

            TempData["Message"] = $"Payment successful for Order #{order.Id}. Waiting for admin approval.";
            return RedirectToAction("Shop", "Pos");
        }

        
        [HttpGet]
        public IActionResult Cancel(int orderId)
        {
            TempData["Error"] = $"Payment for Order #{orderId} was canceled.";
            return RedirectToAction("Shop", "Pos");
        }

        // Helper to compute total from JSON cart
        private decimal GetOrderTotal(string cartJson)
        {
            try
            {
                var cart = System.Text.Json.JsonSerializer.Deserialize<
                    System.Collections.Generic.List<CartItem>>(cartJson);
                return cart?.Sum(c => c.Price * c.Quantity) ?? 0;
            }
            catch
            {
                return 0;
            }
        }
    }
}
