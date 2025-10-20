using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Helpers;
using WebAppProject.Models;
using WebAppProject.Services;

namespace WebAppProject.Controllers
{
    public class PosController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;

        public PosController(AppDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // 1️⃣ Show product list
        public async Task<IActionResult> Shop()
        {
            var products = await _context.Products.ToListAsync();
            return View(products);
        }

        // 2️⃣ Place order → For cash: Save to PendingOrders + Send email with Pay link
        //                  For credit: Create Sale + AR + Send invoice email + GL entries
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(string cartData, string customerName, string customerEmail, bool isCredit = false)
        {
            if (string.IsNullOrEmpty(cartData) || string.IsNullOrEmpty(customerName) || string.IsNullOrEmpty(customerEmail))
            {
                TempData["Error"] = "Invalid order details.";
                return RedirectToAction("Shop");
            }

            try
            {
                var cart = JsonSerializer.Deserialize<List<CartItem>>(cartData);
                if (cart == null || !cart.Any() || cart.Any(c => c.Quantity <= 0))
                {
                    TempData["Error"] = "Invalid or empty cart.";
                    return RedirectToAction("Shop");
                }

                decimal total = cart.Sum(c => c.Price * c.Quantity);

                if (isCredit)
                {
                    // CREDIT SALE: Immediate Sale + AR creation (no payment gateway)
                    var sale = await CreateCreditSale(cart, customerName, total);
                    if (sale == null)
                    {
                        TempData["Error"] = "Failed to create credit sale. Check inventory.";
                        return RedirectToAction("Shop");
                    }

                    // Create AR record (only for credit sales; sync DueDate and Amount)
                    var ar = new AccountsReceivable
                    {
                        CustomerName = customerName,
                        Amount = total,
                        InvoiceDate = DateTime.Now,
                        DueDate = sale.DueDate, // Sync with Sale
                        AmountPaid = 0m,
                        Status = ReceivableStatus.Unpaid,
                        InvoiceNumber = $"INV-{sale.Id}",
                        Notes = "Credit sale from POS"
                        // Optional: SaleId = sale.Id; // If you add SaleId FK to AR model for linking
                    };
                    _context.AccountsReceivables.Add(ar);
                    await _context.SaveChangesAsync();

                    // Log GL Transaction for credit sale (Debit AR, Credit Revenue)
                    await CreateGLTransaction(sale.Id, "Credit sale created", total, "Accounts Receivable", "Sales Revenue", arId: ar.Id);

                    // Optional: COGS/Inventory GL (uncomment for full cost accounting)
                    // decimal totalCost = cart.Sum(c => GetProductCost(c.ProductId) * c.Quantity);
                    // await CreateGLTransaction(sale.Id, "COGS for credit sale", totalCost, "Cost of Goods Sold", "Inventory");

                    // Email invoice
                    string invoiceHtml = GenerateInvoiceHtml(ar, cart);
                    await _emailService.SendEmailAsync(customerEmail, $"Invoice {ar.InvoiceNumber} - Payment Due", invoiceHtml);

                    TempData["Message"] = $"Credit sale #{sale.Id} created successfully (Status: {sale.Status}). Invoice sent to {customerEmail}.";
                    return RedirectToAction("OrderSuccess", new { id = sale.Id });
                }
                else
                {
                    // CASH SALE: Original flow - PendingOrder + Pay link
                    var pendingOrder = new PendingOrder
                    {
                        CustomerName = customerName,
                        CustomerEmail = customerEmail,
                        CartJson = cartData,
                        IsPaid = false,
                        IsApproved = false,
                        DatePlaced = DateTime.Now
                    };

                    _context.PendingOrders.Add(pendingOrder);
                    await _context.SaveChangesAsync();

                    // Email with payment link (continuation from Part 1)
                    string payLink = Url.Action("PayPendingOrder", "Pos", new { orderId = pendingOrder.Id }, Request.Scheme);

                    string confirmationHtml = $@"
                        <h2>Hi {customerName},</h2>
                        <p>Thank you for placing an order with <b>My POS Store</b>!</p>
                        <p>Your order <b>#{pendingOrder.Id}</b> has been received and is pending payment.</p>
                        <p>Total: ₱{total:N2}</p>
                        <p>
                            <a href='{payLink}' style='
                                padding:10px 20px;
                                background:#28a745;
                                color:white;
                                text-decoration:none;
                                border-radius:5px;'>
                                Pay Now
                            </a>
                        </p>
                        <br/>
                        <p><i>This is an automated confirmation email.</i></p>
                    ";

                    await _emailService.SendEmailAsync(customerEmail, "Order Received - Pending Payment", confirmationHtml);

                    TempData["Message"] = "Order placed! A payment link was sent to your email.";
                    return RedirectToAction("Shop");
                }
            }
            catch (JsonException)
            {
                TempData["Error"] = "Invalid cart data.";
                return RedirectToAction("Shop");
            }
            catch (DbUpdateException ex)
            {
                TempData["Error"] = "Database error (e.g., inventory conflict). Please try again.";
                // Log ex if you have ILogger
                return RedirectToAction("Shop");
            }
            catch (Exception)
            {
                TempData["Error"] = "An error occurred while placing the order. Please try again.";
                return RedirectToAction("Shop");
            }
        }

        // 3️⃣ Pay order → Redirect to PayMongo Checkout (only for cash sales)
        [HttpGet]
        public async Task<IActionResult> PayPendingOrder(int orderId, [FromServices] PayMongoService payMongo)
        {
            var order = await _context.PendingOrders.FindAsync(orderId);
            if (order == null) return NotFound();

            var cart = JsonSerializer.Deserialize<List<CartItem>>(order.CartJson);
            if (cart == null) return BadRequest("Invalid cart data.");

            decimal amount = cart.Sum(c => c.Price * c.Quantity);

            // Create PayMongo Checkout Session
            var session = await payMongo.CreateCheckoutSession(
                amount,
                order.CustomerEmail,
                Url.Action("PaymentSuccess", "Pos", new { orderId = order.Id }, Request.Scheme),
                Url.Action("PaymentCancel", "Pos", new { orderId = order.Id }, Request.Scheme)
            );

            string url = session.CheckoutUrl;
            string referenceId = session.Reference;

            // Save Transaction Log (no details yet - pending)
            if (!string.IsNullOrEmpty(referenceId))
            {
                var transaction = new Transaction
                {
                    Description = $"Checkout created for Pending Order #{order.Id}",
                    Reference = referenceId,
                    PayMongoReference = referenceId,
                    TransactionDate = DateTime.Now
                };
                _context.Transactions.Add(transaction);
                await _context.SaveChangesAsync();
            }

            if (string.IsNullOrEmpty(url))
            {
                TempData["Error"] = "Failed to connect to PayMongo.";
                return RedirectToAction("Shop");
            }

            return Redirect(url);
        }

        // 4️⃣ ✅ Payment Success (cash sale only)
        [HttpGet]
        public async Task<IActionResult> PaymentSuccess(int orderId, string reference = null)
        {
            var order = await _context.PendingOrders.FindAsync(orderId);
            if (order == null) return NotFound();

            if (!order.IsPaid)
            {
                order.IsPaid = true;
                order.PayMongoReference = reference; // From model
                await _context.SaveChangesAsync();

                var cart = JsonSerializer.Deserialize<List<CartItem>>(order.CartJson);
                if (cart == null) return BadRequest("Invalid cart data.");

                // Create Sale + Deduct Inventory (no AR for cash; set Paid status)
                var sale = await ProcessSaleAndInventory(cart, "Cash sale from PayMongo", reference, isCredit: false);
                if (sale == null)
                {
                    TempData["Error"] = "Failed to process sale. Check inventory.";
                    return RedirectToAction("PaymentCancel", new { orderId });
                }

                // Update for cash payment (full payment)
                sale.AmountPaid = sale.TotalAmount;
                sale.PaymentMethod = "PayMongo";
                sale.PayMongoReference = reference;
                // DueDate remains null; Status computes to "Paid"
                _context.Sales.Update(sale);
                await _context.SaveChangesAsync();

                // Log GL Transaction for cash sale (Debit Cash, Credit Revenue)
                await CreateGLTransaction(sale.Id, "Cash sale completed", sale.TotalAmount, "Cash", "Sales Revenue");

                // Optional: COGS/Inventory GL (uncomment for full cost accounting)
                // decimal totalCost = cart.Sum(c => GetProductCost(c.ProductId) * c.Quantity);
                // await CreateGLTransaction(sale.Id, "COGS for cash sale", totalCost, "Cost of Goods Sold", "Inventory");

                // Send confirmation email
                string paymentHtml = $@"
                    <h2>Hi {order.CustomerName},</h2>
                    <p>Your payment for sale <b>#{sale.Id}</b> was successful ✅ (Status: {sale.Status})</p>
                    <p>Payment Method: {sale.PaymentMethod} | Amount Paid: ₱{sale.AmountPaid:N2}</p>
                    <p>We’ll notify you when your order is approved by admin.</p>
                    <br/>
                    <p><i>Thank you for shopping with My POS Store!</i></p>
                ";
                await _emailService.SendEmailAsync(order.CustomerEmail, "Payment Successful", paymentHtml);

                // Clean up pending order
                _context.PendingOrders.Remove(order);
                await _context.SaveChangesAsync();

                return RedirectToAction("OrderSuccess", new { id = sale.Id });
            }

            return RedirectToAction("OrderSuccess", new { id = order.Id });
        }

        // 5️⃣ ❌ Payment Cancelled (cash only)
        [HttpGet]
        public async Task<IActionResult> PaymentCancel(int orderId, string reference = null)
        {
            var order = await _context.PendingOrders.FindAsync(orderId);
            if (order != null)
            {
                var transaction = new Transaction
                {
                    Description = $"Payment cancelled for Pending Order #{order.Id}",
                    Reference = reference ?? "N/A",
                    PayMongoReference = reference,
                    TransactionDate = DateTime.Now
                };
                _context.Transactions.Add(transaction);
                await _context.SaveChangesAsync();
            }

            TempData["Error"] = "Payment was cancelled or failed.";
            return RedirectToAction("Shop");
        }

        // 6️⃣ Order success page (works for both cash/credit; shows Sale details)
        public async Task<IActionResult> OrderSuccess(int id)
        {
            var sale = await _context.Sales
                .Include(s => s.SaleItems)
                .ThenInclude(si => si.Product)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null) return NotFound();

            // Pass model properties to view (e.g., for display)
            ViewBag.Status = sale.Status;
            ViewBag.PaymentMethod = sale.PaymentMethod;
            ViewBag.AmountPaid = sale.AmountPaid.ToString("C");
            ViewBag.DueDate = sale.DueDate?.ToShortDateString() ?? "N/A";

            return View(sale);
        }

        // 7️⃣ View all transactions (including AR-linked ones)
        [HttpGet]
        public async Task<IActionResult> Transactions()
        {
            var transactions = await _context.Transactions
                .Include(t => t.Sale) // Optional: Load related Sale
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();

            return View(transactions);
        }

        // Helper: Create credit sale (Sale + Inventory deduction)
        private async Task<Sale?> CreateCreditSale(List<CartItem> cart, string customerName, decimal total)
        {
            // Basic inventory check using Stock and ReorderLevel
            foreach (var item in cart)
            {
                var product = await _context.Products.FindAsync(item.ProductId);
                if (product == null || product.Stock < item.Quantity)
                {
                    TempData["Error"] = $"Insufficient stock for {item.Name} (ID {item.ProductId}). Available: {product?.Stock ?? 0}.";
                    return null;
                }
            }

            // Create Sale + Deduct Inventory (credit mode)
            return await ProcessSaleAndInventory(cart, $"Credit sale for {customerName}", null, isCredit: true);
        }

        // Helper: Process Sale creation + Inventory deduction (shared for cash/credit)
        private async Task<Sale?> ProcessSaleAndInventory(List<CartItem> cart, string description, string? payMongoRef, bool isCredit)
        {
            try
            {
                var sale = new Sale
                {
                    Date = DateTime.Now,
                    TotalAmount = cart.Sum(c => c.Price * c.Quantity),
                    AmountPaid = isCredit ? 0m : cart.Sum(c => c.Price * c.Quantity), // Full for cash, 0 for credit
                    DueDate = isCredit ? DateTime.Now.AddDays(30) : null, // Only for credit
                    PaymentMethod = isCredit ? "Credit" : "Cash", // Default; override for PayMongo
                    PayMongoReference = payMongoRef, // For cash/PayMongo
                    SaleItems = new List<SaleItem>() // Will populate after save
                };

                _context.Sales.Add(sale);
                await _context.SaveChangesAsync(); // Save to get sale.Id

                // Populate SaleItems with FK and subtotals
                decimal totalSubtotals = 0m;
                foreach (var cartItem in cart)
                {
                    var saleItem = new SaleItem
                    {
                        SaleId = sale.Id, // FK
                        ProductId = cartItem.ProductId,
                        Quantity = cartItem.Quantity,
                        Price = cartItem.Price,
                        SubTotal = cartItem.Price * cartItem.Quantity // Computed
                    };
                    sale.SaleItems.Add(saleItem);
                    totalSubtotals += saleItem.SubTotal;
                }
                sale.TotalAmount = totalSubtotals; // Ensure consistency
                _context.Sales.Update(sale); // Update with items
                await _context.SaveChangesAsync();

                // Deduct inventory using Stock
                decimal totalCost = 0m; // For optional COGS
                foreach (var saleItem in sale.SaleItems)
                {
                    var product = await _context.Products.FindAsync(saleItem.ProductId);
                    if (product != null)
                    {
                        product.Stock -= saleItem.Quantity;
                        totalCost += product.Cost * saleItem.Quantity; // Accumulate for COGS
                        if (product.Stock < product.ReorderLevel)
                        {
                            TempData["Warning"] = $"Reorder alert: {product.Name} stock low ({product.Stock} < {product.ReorderLevel}).";
                        }
                        _context.Products.Update(product);
                    }
                }
                await _context.SaveChangesAsync();

                // Log transaction (basic; GL details added in CreateGLTransaction)
                var transaction = new Transaction
                {
                    Description = description,
                    Reference = $"SALE-{sale.Id}",
                    PayMongoReference = payMongoRef,
                    SaleId = sale.Id, // FK
                    TransactionDate = DateTime.Now
                };
                _context.Transactions.Add(transaction);
                await _context.SaveChangesAsync();

                return sale;
            }
            catch (DbUpdateException ex)
            {
                TempData["Error"] = "Database error during sale processing (e.g., stock conflict).";
                // Log ex if ILogger available
                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Helper: Create GL Transaction (Transaction + TransactionDetail for double-entry, dynamic via AccountingAccount)
        private async Task CreateGLTransaction(int saleId, string description, decimal amount, string debitAccountName, string creditAccountName, int? arId = null)
        {
            try
            {
                // Query AccountingAccount for debit and credit accounts
                var debitAccount = await _context.AccountingAccounts.FirstOrDefaultAsync(a => a.AccountName == debitAccountName);
                var creditAccount = await _context.AccountingAccounts.FirstOrDefaultAsync(a => a.AccountName == creditAccountName);

                if (debitAccount == null || creditAccount == null)
                {
                    TempData["Error"] = $"GL posting failed: Account '{debitAccountName}' or '{creditAccountName}' not found.";
                    return;
                }

                // Create Transaction
                var transaction = new Transaction
                {
                    Description = description,
                    Reference = $"SALE-{saleId}",
                    SaleId = saleId, // FK
                    TransactionDate = DateTime.Now
                };
                _context.Transactions.Add(transaction);
                await _context.SaveChangesAsync(); // Save to get TransactionId

                // Create Debit TransactionDetail
                var debitDetail = new TransactionDetail
                {
                    TransactionId = transaction.TransactionId, // FK
                    AccountingAccountId = debitAccount.AccountingAccountId, // Dynamic ID
                    Debit = amount,
                    Credit = 0m
                };
                _context.TransactionDetails.Add(debitDetail);

                // Create Credit TransactionDetail
                var creditDetail = new TransactionDetail
                {
                    TransactionId = transaction.TransactionId, // FK
                    AccountingAccountId = creditAccount.AccountingAccountId, // Dynamic ID
                    Debit = 0m,
                    Credit = amount
                };
                _context.TransactionDetails.Add(creditDetail);

                await _context.SaveChangesAsync();

                // Optional: Link to AR if provided
                if (arId.HasValue)
                {
                    // Update Transaction with AR reference if needed (e.g., add ARId property to Transaction model)
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "GL posting error. Transaction saved but details failed.";
                // Log ex if ILogger available
            }
        }

        // Helper: Generate invoice HTML for credit sales (uses CartItem.Name)
        private string GenerateInvoiceHtml(AccountsReceivable ar, List<CartItem> cart)
        {
            var itemsHtml = string.Join("", cart.Select(c => $"<tr><td>{c.Name}</td><td>{c.Quantity}</td><td>₱{c.Price:N2}</td><td>₱{(c.Price * c.Quantity):N2}</td></tr>"));
            return $@"
                <h2>Invoice {ar.InvoiceNumber}</h2>
                <p>Dear {ar.CustomerName},</p>
                <p>Sale ID: Linked to Sale #{ar.Notes?.Split(' ')[2] ?? "N/A"} | Invoice Date: {ar.InvoiceDate:yyyy-MM-dd}<br/>
                Due Date: {ar.DueDate:yyyy-MM-dd} | Status: {ar.Status}<br/>
                Total Amount: ₱{ar.Amount:N2}</p>
                <table border='1' style='border-collapse:collapse; width:100%;'>
                    <thead>
                        <tr style='background:#f8f9fa;'>
                            <th style='padding:8px; text-align:left;'>Item</th>
                            <th style='padding:8px; text-align:center;'>Qty</th>
                            <th style='padding:8px; text-align:right;'>Price</th>
                            <th style='padding:8px; text-align:right;'>Subtotal</th>
                        </tr>
                    </thead>
                    <tbody>
                        {itemsHtml}
                        <tr style='font-weight:bold;'>
                            <td colspan='3' style='text-align:right;'>Total</td>
                            <td style='text-align:right;'>₱{ar.Amount:N2}</td>
                        </tr>
                    </tbody>
                </table>
                <p>Please remit payment by the due date. Contact us for questions or disputes.</p>
                <p><i>This is an automated invoice from My POS Store.</i></p>
            ";
        }

        // Helper: Get product cost (for optional COGS calculation)
        private async Task<decimal> GetProductCost(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            return product?.Cost ?? 0m;
        }
    }
}
