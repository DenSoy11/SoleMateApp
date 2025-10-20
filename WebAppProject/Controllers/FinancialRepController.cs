using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Mvc;
using WebAppProject.Data;
using WebAppProject.Models;
using WebAppProject.ViewModels;

namespace WebAppProject.Controllers
{
    public class FinancialRepController : Controller
    {
        private readonly AppDbContext _context;
        public FinancialRepController(AppDbContext context) => _context = context;
        public async Task<IActionResult> Index(DateTime? asOfDate)
        {
            DateTime asOf = asOfDate?.Date.AddDays(1).AddTicks(-1) ?? DateTime.Now;

            // reuse Balance Sheet and Income Statement logic
            var incomeController = new IncomeStatementController(_context);
            var balanceController = new BalanceSheetController(_context);

            var incomeVm = (await incomeController.Index(null, asOf) as ViewResult)?.Model as IncomeStatementVm;
            var balanceVm = (await balanceController.Index(asOf) as ViewResult)?.Model as BalanceSheetVm;

            var vm = new FinancialReportVm
            {
                AsOf = asOf,
                IncomeStatement = incomeVm,
                BalanceSheet = balanceVm
            };

            return View(vm);
        }

        // Export Financial Report as PDF
        public async Task<IActionResult> ExportPdf(DateTime? asOfDate)
        {
            var vm = (await Index(asOfDate) as ViewResult)?.Model as FinancialReportVm;
            using var stream = new MemoryStream();
            var doc = new Document(PageSize.A4, 24, 24, 24, 24);
            PdfWriter.GetInstance(doc, stream);
            doc.Open();

            var title = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
            var normal = FontFactory.GetFont(FontFactory.HELVETICA, 10);

            doc.Add(new Paragraph($"Financial Report as of {vm.AsOf:yyyy-MM-dd}", title));
            doc.Add(new Paragraph(" "));

            // Income Statement Summary
            doc.Add(new Paragraph("INCOME STATEMENT", title));
            foreach (var r in vm.IncomeStatement.Revenues)
                doc.Add(new Paragraph($"{r.AccountName}: {r.Amount:N2}", normal));
            foreach (var e in vm.IncomeStatement.Expenses)
                doc.Add(new Paragraph($"{e.AccountName}: {e.Amount:N2}", normal));
            doc.Add(new Paragraph($"Net Income: {vm.IncomeStatement.NetIncome:N2}", title));
            doc.Add(new Paragraph(" "));

            // Balance Sheet Summary
            doc.Add(new Paragraph("BALANCE SHEET", title));
            doc.Add(new Paragraph($"Total Assets: {vm.BalanceSheet.TotalAssets:N2}", normal));
            doc.Add(new Paragraph($"Total Liabilities: {vm.BalanceSheet.TotalLiabilities:N2}", normal));
            doc.Add(new Paragraph($"Total Equity: {vm.BalanceSheet.TotalEquity:N2}", normal));
            doc.Add(new Paragraph($"Liabilities + Equity: {vm.BalanceSheet.LiabilitiesPlusEquity:N2}", normal));

            doc.Close();
            return File(stream.ToArray(), "application/pdf", $"FinancialReport_{DateTime.Now:yyyyMMdd}.pdf");
        }
    }
}
    
