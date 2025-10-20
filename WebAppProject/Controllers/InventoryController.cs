using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class InventoryController : Controller
    {
        private readonly AppDbContext _context;

        public InventoryController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _context.Products.ToListAsync();
            return View("~/Views/Admin/Inventory/Index.cshtml", products);
        }

        public async Task<IActionResult> AdjustStock(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products.FirstOrDefaultAsync(m => m.Id == id);
            if (product == null) return NotFound();

            ViewBag.ProductName = product.Name;
            ViewBag.Suppliers = await _context.Suppliers.ToListAsync(); 

            return View("~/Views/Admin/Inventory/AdjustStock.cshtml", product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdjustStock(int id, int quantity, decimal cost, int supplierId, bool markAsPaid)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            if (quantity <= 0)
            {
                ModelState.AddModelError("", "Quantity must be greater than zero for purchase.");
                return RedirectToAction(nameof(Index));
            }

            var total = quantity * cost;
            var purchase = new Purchase
            {
                SupplierId = supplierId,
                Date = DateTime.Now,
                TotalAmount = total,
                AmountPaid = markAsPaid ? total : 0,
                DueDate = markAsPaid ? null : DateTime.Now.AddDays(30), 
                PurchaseItems = new List<PurchaseItem>
        {
            new PurchaseItem
            {
                ProductId = id,
                Quantity = quantity,
                Price = cost,
                SubTotal = total
            }
        }
            };

            _context.Purchases.Add(purchase);

            product.Stock += quantity;

            var transaction = new Inventory
            {
                ProductId = id,
                Quantity = quantity,
                TransactionType = "In",
                Date = DateTime.Now
            };
            _context.Inventory.Add(transaction);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}
