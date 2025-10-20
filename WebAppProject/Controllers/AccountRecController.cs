using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Controllers
{
    [Authorize] 
    public class AccountRecController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<AccountRecController> _logger;

        public AccountRecController(AppDbContext context, ILogger<AccountRecController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: AccountReceivable/Index
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, string search = null, string statusFilter = null)
        {
            var query = _context.AccountsReceivables.AsQueryable();

            // Optional: Eager load related entities for performance (e.g., if model has navigation properties)
            // query = query.Include(ar => ar.Customer).Include(ar => ar.SalesOrder);

            // Search (includes new InvoiceNumber property)
            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(ar => ar.CustomerName.ToLower().Contains(search) || ar.InvoiceNumber.ToLower().Contains(search));
            }

            // Filter by status (handle string-to-enum parsing to avoid type mismatch)
            if (!string.IsNullOrEmpty(statusFilter) && Enum.TryParse<ReceivableStatus>(statusFilter, true, out var statusEnum)) // true = ignore case
            {
                query = query.Where(ar => ar.Status == statusEnum);
            }

            var totalItems = await query.CountAsync();
            var receivables = await query
                .OrderByDescending(ar => ar.InvoiceDate) // Default sort by recent invoices (ERP-friendly)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize; // For view display
            ViewBag.TotalItems = totalItems; // For view display (e.g., "Showing X of Y")
            ViewBag.Search = search;
            ViewBag.StatusFilter = statusFilter;

            _logger.LogInformation("Retrieved {Count} accounts receivable (page {Page}, total {Total}) with filters.", receivables.Count, page, totalItems);
            return View(receivables);
        }

        // GET: AccountReceivable/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                _logger.LogWarning("Details called with null ID.");
                return NotFound();
            }

            var accountReceivable = await _context.AccountsReceivables
                .FirstOrDefaultAsync(m => m.Id == id);

            if (accountReceivable == null)
            {
                _logger.LogWarning("Account receivable with ID {Id} not found.", id);
                return NotFound();
            }

            // Optional: Load related data for ERP context (e.g., linked sales order)
            // accountReceivable.SalesOrder = await _context.SalesOrders.FindAsync(accountReceivable.SalesOrderId);

            return View(accountReceivable);
        }

        // GET: AccountReceivable/Create
        public IActionResult Create()
        {
            var model = new AccountsReceivable
            {
                InvoiceDate = DateTime.Now, // Default to today
                Status = ReceivableStatus.Unpaid
            };
            return View(model);
        }

        // POST: AccountReceivable/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AccountsReceivable accountReceivable)
        {
            if (ModelState.IsValid)
            {
                // Custom validation for business rules (model already has [Range] etc.)
                if (accountReceivable.Amount <= 0)
                {
                    ModelState.AddModelError(nameof(accountReceivable.Amount), "Amount must be greater than zero.");
                }
                if (accountReceivable.AmountPaid < 0)
                {
                    ModelState.AddModelError(nameof(accountReceivable.AmountPaid), "Amount paid cannot be negative.");
                }
                if (string.IsNullOrWhiteSpace(accountReceivable.InvoiceNumber))
                {
                    // Auto-generate InvoiceNumber for ERP (customize format as needed)
                    accountReceivable.InvoiceNumber = $"INV-{DateTime.Now:yyyyMMdd-HHmmss}";
                }
                if (!accountReceivable.DueDate.HasValue)
                {
                    // Auto-set DueDate (e.g., 30 days from InvoiceDate - ERP best practice)
                    accountReceivable.DueDate = accountReceivable.InvoiceDate.AddDays(30);
                }

                if (!ModelState.IsValid)
                {
                    return View(accountReceivable);
                }

                try
                {
                    UpdateStatus(accountReceivable);

                    // Optional ERP integration: Link to sales order and update inventory COGS
                    // if (accountReceivable.SalesOrderId.HasValue)
                    // {
                    //     var salesOrder = await _context.SalesOrders.FindAsync(accountReceivable.SalesOrderId.Value);
                    //     salesOrder.Status = "Invoiced"; // Example update
                    //     _context.Update(salesOrder);
                    // }

                    _context.Add(accountReceivable); // Use Add for new records
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Created account receivable ID {Id}.", accountReceivable.Id);
                    TempData["SuccessMessage"] = "Account receivable created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Database error creating account receivable.");
                    ModelState.AddModelError("", "An error occurred while saving. Please try again.");
                }
            }
            return View(accountReceivable);
        }

        // GET: AccountReceivable/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var accountReceivable = await _context.AccountsReceivables.FindAsync(id);
            if (accountReceivable == null)
            {
                return NotFound();
            }
            return View(accountReceivable);
        }

        // POST: AccountReceivable/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AccountsReceivable accountReceivable)
        {
            if (id != accountReceivable.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Custom validation (same as Create)
                if (accountReceivable.Amount <= 0)
                {
                    ModelState.AddModelError(nameof(accountReceivable.Amount), "Amount must be greater than zero.");
                }
                if (accountReceivable.AmountPaid < 0)
                {
                    ModelState.AddModelError(nameof(accountReceivable.AmountPaid), "Amount paid cannot be negative.");
                }
                if (string.IsNullOrWhiteSpace(accountReceivable.InvoiceNumber))
                {
                    ModelState.AddModelError(nameof(accountReceivable.InvoiceNumber), "Invoice number is required.");
                }

                if (!ModelState.IsValid)
                {
                    return View(accountReceivable);
                }

                try
                {
                    UpdateStatus(accountReceivable);

                    // Optional ERP integration (same as Create)
                    // ...

                    _context.Update(accountReceivable);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Updated account receivable ID {Id}.", accountReceivable.Id);
                    TempData["SuccessMessage"] = "Account receivable updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (!_context.AccountsReceivables.Any(e => e.Id == accountReceivable.Id))
                    {
                        _logger.LogWarning("Account receivable ID {Id} not found during update.", accountReceivable.Id);
                        return NotFound();
                    }
                    else
                    {
                        _logger.LogError(ex, "Concurrency error updating account receivable ID {Id}.", accountReceivable.Id);
                        ModelState.AddModelError("", "Unable to update due to concurrent changes. Please refresh and try again.");
                    }
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Database error updating account receivable ID {Id}.", accountReceivable.Id);
                    ModelState.AddModelError("", "An error occurred while saving. Please try again.");
                }
            }
            return View(accountReceivable);
        }

        // GET: AccountReceivable/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                _logger.LogWarning("Delete called with null ID.");
                return NotFound();
            }

            var accountReceivable = await _context.AccountsReceivables
                .FirstOrDefaultAsync(m => m.Id == id);
            if (accountReceivable == null)
            {
                _logger.LogWarning("Account receivable with ID {Id} not found for deletion.", id);
                return NotFound();
            }

            return View(accountReceivable);
        }

        // POST: AccountReceivable/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var accountReceivable = await _context.AccountsReceivables.FindAsync(id);
                if (accountReceivable == null)
                {
                    _logger.LogWarning("Account receivable ID {Id} not found for deletion.", id);
                    return NotFound();
                }

                // Optional: Soft delete for ERP audit (add IsDeleted bool to model if needed)
                // accountReceivable.IsDeleted = true;
                // _context.Update(accountReceivable);

                _context.AccountsReceivables.Remove(accountReceivable);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Deleted account receivable ID {Id}.", id);
                TempData["SuccessMessage"] = "Account receivable deleted successfully.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error deleting account receivable ID {Id}.", id);
                TempData["ErrorMessage"] = "An error occurred while deleting. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }

        private void UpdateStatus(AccountsReceivable accountReceivable)
        {
            if (accountReceivable.AmountPaid >= accountReceivable.Amount)
                accountReceivable.Status = ReceivableStatus.Paid;
            else if (accountReceivable.AmountPaid > 0)
                accountReceivable.Status = ReceivableStatus.Partial;
            else
                accountReceivable.Status = ReceivableStatus.Unpaid;
        }
    }
}
