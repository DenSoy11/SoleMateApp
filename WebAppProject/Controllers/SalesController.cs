using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using WebAppProject.Data;
using WebAppProject.Models;
using WebAppProject.Services;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class SalesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly PayMongoService _payMongo;
        private readonly AccountingService _accountingService;

        public SalesController(AppDbContext context, PayMongoService payMongo, AccountingService accountingService)
        {
            _context = context;
            _payMongo = payMongo;
            _accountingService = accountingService;
        }

        
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                                         .Where(p => p.Stock > 0)
                                         .ToListAsync();
            return View(products);
        }

        
        [HttpGet]
        public IActionResult Checkout()
        {
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout(string cartData)
        {
            if (string.IsNullOrEmpty(cartData))
                return RedirectToAction(nameof(Index));

            TempData["CartData"] = cartData;
            return RedirectToAction(nameof(SelectPayment));
        }

        [HttpGet]
        public IActionResult SelectPayment()
        {
            var cartData = TempData["CartData"] as string;
            if (string.IsNullOrEmpty(cartData))
                return RedirectToAction(nameof(Index));

            ViewBag.CartData = cartData;
            return View();
        }

      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayCash(string cartData)
        {
            var sale = await FinalizeSale(cartData, "Cash", isPaid: true);
            return RedirectToAction("Receipt", new { id = sale.Id });
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayOnCredit(string cartData)
        {
            var sale = await FinalizeSale(cartData, "Credit", isPaid: false);
            return RedirectToAction("Receipt", new { id = sale.Id });
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayWithPayMongo(string cartData)
        {
            var items = JsonConvert.DeserializeObject<List<CartItem>>(cartData);
            if (items == null || !items.Any()) return RedirectToAction(nameof(Index));

            var amount = items.Sum(i => i.Price * i.Quantity);

           
            var session = await _payMongo.CreateCheckoutSession(
                amount: amount,
                email: "admin@store.com",
                successUrl: Url.Action("PayMongoSuccess", "Sales", null, Request.Scheme),
                cancelUrl: Url.Action("PayMongoCancel", "Sales", null, Request.Scheme)
            );

            if (string.IsNullOrEmpty(session.CheckoutUrl))
            {
                TempData["Error"] = "Failed to create PayMongo session.";
                return RedirectToAction(nameof(Index));
            }

           
            _context.Transactions.Add(new Transaction
            {
                Description = $"Checkout created via PayMongo for ₱{amount:N2}",
                Reference = session.Reference,
                TransactionDate = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["CartData"] = cartData;
            return Redirect(session.CheckoutUrl);
        }


        [HttpGet]
        public async Task<IActionResult> PayMongoSuccess()
        {
            var cartData = TempData["CartData"] as string;
            if (string.IsNullOrEmpty(cartData)) return RedirectToAction(nameof(Index));

            var sale = await FinalizeSale(cartData, "PayMongo", isPaid: true);
            return RedirectToAction("Receipt", new { id = sale.Id });
        }

        [HttpGet]
        public IActionResult PayMongoCancel()
        {
            TempData["Error"] = "Payment was cancelled.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Receipt(int id)
        {
            var sale = await _context.Sales
                                     .Include(s => s.SaleItems)
                                     .ThenInclude(si => si.Product)
                                     .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null) return NotFound();

            return View(sale);
        }


        private async Task<Sale> FinalizeSale(string cartData, string method, bool isPaid = false)
        {
            var items = JsonConvert.DeserializeObject<List<CartItem>>(cartData);
            if (items == null || !items.Any()) return null;

            var total = items.Sum(i => i.Price * i.Quantity);

            var sale = new Sale
            {
                Date = DateTime.Now,
                TotalAmount = total,
                PaymentMethod = method,
                AmountPaid = (method == "Cash" || method == "PayMongo" || isPaid) ? total : 0,
                DueDate = (method == "Credit") ? DateTime.Now.AddDays(30) : null,
                SaleItems = new List<SaleItem>()
            };

            decimal totalCOGS = 0;

            foreach (var item in items)
            {
                var product = await _context.Products.FindAsync(item.ProductId);
                if (product == null || product.Stock < item.Quantity) continue;

                product.Stock -= item.Quantity;

                sale.SaleItems.Add(new SaleItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = product.Price,
                    SubTotal = product.Price * item.Quantity
                });

                _context.Inventory.Add(new Inventory
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    TransactionType = "Out",
                    Date = DateTime.Now
                });

                totalCOGS += item.Quantity * product.Cost;
            }

            // ✅ Save sale first to get its Id
            _context.Sales.Add(sale);
            await _context.SaveChangesAsync();

            // ✅ Create linked AccountsReceivable
            var receivable = new AccountsReceivable
            {
                InvoiceNumber = $"INV-{DateTime.Now:yyyyMMddHHmmss}",
                CustomerName = "Walk-in Customer",
                InvoiceDate = sale.Date,
                DueDate = sale.DueDate ?? sale.Date.AddDays(30),
                Amount = sale.TotalAmount,
                AmountPaid = sale.AmountPaid,
                Notes = $"Generated from Sale ID {sale.Id}",
                Status = (sale.AmountPaid >= sale.TotalAmount)
                    ? ReceivableStatus.Paid
                    : (sale.AmountPaid > 0 ? ReceivableStatus.Partial : ReceivableStatus.Unpaid)
            };

            _context.AccountsReceivables.Add(receivable);
            await _context.SaveChangesAsync();

            // ✅ Link them via FK (DO NOT overwrite Sale.Id)
            sale.AccountsReceivableId = receivable.Id;
            _context.Sales.Update(sale);
            await _context.SaveChangesAsync();

            // ✅ Accounting Journal Entry (optional)
            await _accountingService.CreateSaleJournalEntry(sale, totalCOGS);

            return sale;
        }

        public async Task<IActionResult> Records(string? search, string? status, DateTime? from, DateTime? to)
        {
            var query = _context.Sales
                .Include(s => s.SaleItems)
                .ThenInclude(si => si.Product)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(s =>
                    s.Id.ToString().Contains(search) ||
                    s.PaymentMethod.Contains(search));
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(s => s.Status == status);
            }

            if (from.HasValue)
            {
                query = query.Where(s => s.Date >= from.Value);
            }

            if (to.HasValue)
            {
                query = query.Where(s => s.Date <= to.Value.AddDays(1)); // include full end date
            }

            var sales = await query.OrderByDescending(s => s.Date).ToListAsync();
            return View(sales);
        }
    }
}
