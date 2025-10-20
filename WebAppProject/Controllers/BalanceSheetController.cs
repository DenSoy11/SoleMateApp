using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using WebAppProject.Data;
using WebAppProject.ViewModels;


namespace WebAppProject.Controllers
{
    public class BalanceSheetController : Controller
    {
        private readonly AppDbContext _context;
        public BalanceSheetController(AppDbContext context) => _context = context;

        public async Task<IActionResult> Index(DateTime? asOfDate)
        {
            DateTime asOf = asOfDate?.Date.AddDays(1).AddTicks(-1) ?? DateTime.Now;

            // Get grouped totals for all accounts up to the asOf date
            var grouped = await _context.JournalEntryDetails
                .Include(d => d.JournalEntry)
                .Where(d => d.JournalEntry.Date <= asOf)
                .GroupBy(d => d.AccountId)
                .Select(g => new
                {
                    AccountId = g.Key,
                    TotalDebit = g.Sum(x => (decimal?)x.Debit) ?? 0m,
                    TotalCredit = g.Sum(x => (decimal?)x.Credit) ?? 0m
                }).ToListAsync();

            var accounts = await _context.ChartOfAccounts.ToListAsync();
            var vm = new BalanceSheetVm { AsOf = asOf };

            // Build Assets, Liabilities, Equity
            foreach (var acc in accounts)
            {
                var g = grouped.FirstOrDefault(x => x.AccountId == acc.Id);
                decimal debit = g?.TotalDebit ?? 0m;
                decimal credit = g?.TotalCredit ?? 0m;

                if (acc.AccountType?.Equals("Asset", StringComparison.OrdinalIgnoreCase) == true)
                {
                    decimal bal = debit - credit;
                    if (bal != 0)
                        vm.Assets.Add(new BalanceSheetRowVm { AccountId = acc.Id, AccountName = acc.AccountName, Amount = bal });
                }
                else if (acc.AccountType?.Equals("Liability", StringComparison.OrdinalIgnoreCase) == true)
                {
                    decimal bal = credit - debit;
                    if (bal != 0)
                        vm.Liabilities.Add(new BalanceSheetRowVm { AccountId = acc.Id, AccountName = acc.AccountName, Amount = bal });
                }
                else if (acc.AccountType?.Equals("Equity", StringComparison.OrdinalIgnoreCase) == true)
                {
                    decimal bal = credit - debit;
                    if (bal != 0)
                        vm.Equity.Add(new BalanceSheetRowVm { AccountId = acc.Id, AccountName = acc.AccountName, Amount = bal });
                }
            }

            // ✅ Compute Net Income without rendering a View
            var netIncome = await ComputeNetIncome(asOf);
            if (netIncome != 0)
            {
                vm.Equity.Add(new BalanceSheetRowVm
                {
                    AccountId = 0,
                    AccountName = "Net Income (Current Period)",
                    Amount = netIncome
                });
            }

            return View(vm);
        }

        // ✅ Helper: compute net income directly (no need to call controller)
        private async Task<decimal> ComputeNetIncome(DateTime asOf)
        {
            var grouped = await _context.JournalEntryDetails
                .Include(d => d.Account)
                .Include(d => d.JournalEntry)
                .Where(d => d.JournalEntry.Date <= asOf)
                .GroupBy(d => d.Account.AccountType)
                .Select(g => new
                {
                    AccountType = g.Key,
                    TotalDebit = g.Sum(x => (decimal?)x.Debit) ?? 0m,
                    TotalCredit = g.Sum(x => (decimal?)x.Credit) ?? 0m
                })
                .ToListAsync();

            decimal totalRevenue = 0, totalExpense = 0;

            foreach (var g in grouped)
            {
                if (g.AccountType?.Equals("Revenue", StringComparison.OrdinalIgnoreCase) == true)
                    totalRevenue += g.TotalCredit - g.TotalDebit;
                else if (g.AccountType?.Equals("Expense", StringComparison.OrdinalIgnoreCase) == true)
                    totalExpense += g.TotalDebit - g.TotalCredit;
            }

            return totalRevenue - totalExpense;
        }

        // 🧾 Export PDF
        public async Task<IActionResult> ExportPdf(DateTime? asOfDate)
        {
            var result = await Index(asOfDate) as ViewResult;
            if (result?.Model is not BalanceSheetVm vm)
                return NotFound("No balance sheet data found.");

            using var stream = new MemoryStream();
            var doc = new Document(PageSize.A4, 24, 24, 24, 24);
            PdfWriter.GetInstance(doc, stream);
            doc.Open();

            var title = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
            var normal = FontFactory.GetFont(FontFactory.HELVETICA, 10);

            doc.Add(new Paragraph($"Balance Sheet as of {vm.AsOf:yyyy-MM-dd}", title));
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph("ASSETS", title));
            foreach (var a in vm.Assets)
                doc.Add(new Paragraph($"{a.AccountName}: {a.Amount:N2}", normal));
            doc.Add(new Paragraph($"Total Assets: {vm.TotalAssets:N2}", title));
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph("LIABILITIES", title));
            foreach (var l in vm.Liabilities)
                doc.Add(new Paragraph($"{l.AccountName}: {l.Amount:N2}", normal));
            doc.Add(new Paragraph($"Total Liabilities: {vm.TotalLiabilities:N2}", title));
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph("EQUITY", title));
            foreach (var e in vm.Equity)
                doc.Add(new Paragraph($"{e.AccountName}: {e.Amount:N2}", normal));
            doc.Add(new Paragraph($"Total Equity: {vm.TotalEquity:N2}", title));
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph($"Liabilities + Equity: {vm.LiabilitiesPlusEquity:N2}", title));
            doc.Close();

            return File(stream.ToArray(), "application/pdf", $"BalanceSheet_{DateTime.Now:yyyyMMdd}.pdf");
        }
    }
}
