using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using WebAppProject.Data;
using WebAppProject.ViewModels;

namespace WebAppProject.Controllers
{
    public class IncomeStatementController : Controller
    {
        private readonly AppDbContext _context;
        public IncomeStatementController(AppDbContext context) => _context = context;

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate)
        {
            DateTime from = fromDate ?? new DateTime(2000, 1, 1);
            DateTime to = toDate?.Date.AddDays(1).AddTicks(-1) ?? DateTime.MaxValue;

            // Group totals per account in date range
            var grouped = await _context.JournalEntryDetails
                .Include(d => d.JournalEntry)
                .Where(d => d.JournalEntry.Date >= from && d.JournalEntry.Date <= to)
                .GroupBy(d => d.AccountId)
                .Select(g => new
                {
                    AccountId = g.Key,
                    TotalDebit = g.Sum(x => (decimal?)x.Debit) ?? 0m,
                    TotalCredit = g.Sum(x => (decimal?)x.Credit) ?? 0m
                }).ToListAsync();

            var accounts = await _context.ChartOfAccounts.ToListAsync();

            var vm = new IncomeStatementVm
            {
                FromDate = from,
                ToDate = to == DateTime.MaxValue ? DateTime.Now : to
            };

            foreach (var acc in accounts)
            {
                var g = grouped.FirstOrDefault(x => x.AccountId == acc.Id);
                decimal debit = g?.TotalDebit ?? 0m;
                decimal credit = g?.TotalCredit ?? 0m;

                // Revenue accounts: credits increase revenue -> amount = credit - debit
                if (acc.AccountType != null &&
                    (acc.AccountType.Equals("Revenue", StringComparison.OrdinalIgnoreCase) ||
                     acc.AccountType.Equals("Income", StringComparison.OrdinalIgnoreCase)))
                {
                    decimal amount = credit - debit;
                    if (amount != 0) vm.Revenues.Add(new IncomeStatementRowVm { AccountId = acc.Id, AccountName = acc.AccountName, Amount = amount });
                }

                // Expense accounts: debits increase expense -> amount = debit - credit
                else if (acc.AccountType != null && acc.AccountType.Equals("Expense", StringComparison.OrdinalIgnoreCase))
                {
                    decimal amount = debit - credit;
                    if (amount != 0) vm.Expenses.Add(new IncomeStatementRowVm { AccountId = acc.Id, AccountName = acc.AccountName, Amount = amount });
                }
            }

            // Optional: sort descending by amount
            vm.Revenues = vm.Revenues.OrderByDescending(r => r.Amount).ToList();
            vm.Expenses = vm.Expenses.OrderByDescending(r => r.Amount).ToList();

            return View(vm);
        }

        

        // PDF export
        public async Task<IActionResult> ExportPdf(DateTime? fromDate, DateTime? toDate)
        {
            var vm = (IncomeStatementVm)(await Index(fromDate, toDate) as ViewResult).Model;

            using var stream = new MemoryStream();
            var doc = new Document(PageSize.A4, 24, 24, 24, 24);
            PdfWriter.GetInstance(doc, stream);
            doc.Open();

            var title = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
            var normal = FontFactory.GetFont(FontFactory.HELVETICA, 10);

            doc.Add(new Paragraph($"Income Statement ({vm.FromDate:yyyy-MM-dd} to {vm.ToDate:yyyy-MM-dd})", title));
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph("Revenues", title));
            foreach (var r in vm.Revenues)
            {
                doc.Add(new Paragraph($"{r.AccountName} : {r.Amount:N2}", normal));
            }
            doc.Add(new Paragraph($"Total Revenue : {vm.TotalRevenue:N2}", title));
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph("Expenses", title));
            foreach (var e in vm.Expenses)
            {
                doc.Add(new Paragraph($"{e.AccountName} : {e.Amount:N2}", normal));
            }
            doc.Add(new Paragraph($"Total Expenses : {vm.TotalExpenses:N2}", title));
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph($"Net Income : {vm.NetIncome:N2}", title));
            doc.Close();

            return File(stream.ToArray(), "application/pdf", $"IncomeStatement_{DateTime.Now:yyyyMMdd}.pdf");
        }
    }
}
