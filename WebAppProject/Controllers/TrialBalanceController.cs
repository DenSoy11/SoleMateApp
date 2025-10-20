using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using WebAppProject.Data;
using WebAppProject.ViewModels;

namespace WebAppProject.Controllers
{
    public class TrialBalanceController : Controller
    {
        private readonly AppDbContext _context;
        public TrialBalanceController(AppDbContext context)
        {
            _context = context;
        }

        // Index with filters
        public async Task<IActionResult> Index(string? search, DateTime? fromDate, DateTime? toDate, bool nonZeroOnly = false)
        {
            // Defaults
            DateTime from = fromDate ?? new DateTime(2000, 1, 1);
            DateTime to = toDate?.Date.AddDays(1).AddTicks(-1) ?? DateTime.MaxValue;

            // Group journal details inside date range by account
            var grouped = await _context.JournalEntryDetails
                .Include(d => d.Account)
                .Include(d => d.JournalEntry)
                .Where(d => d.JournalEntry.Date >= from && d.JournalEntry.Date <= to)
                .GroupBy(d => new { d.AccountId, d.Account.AccountName, d.Account.AccountType })
                .Select(g => new
                {
                    g.Key.AccountId,
                    g.Key.AccountName,
                    g.Key.AccountType,
                    TotalDebit = g.Sum(x => (decimal?)x.Debit) ?? 0m,
                    TotalCredit = g.Sum(x => (decimal?)x.Credit) ?? 0m
                })
                .ToListAsync();

            // Get all accounts so accounts with zero entries also show (if desired)
            var accounts = await _context.ChartOfAccounts.ToListAsync();

            var vm = new TrialBalanceVm
            {
                FromDate = from,
                ToDate = to == DateTime.MaxValue ? DateTime.Now : to,
                NonZeroOnly = nonZeroOnly,
                Search = search
            };

            foreach (var a in accounts)
            {
                var g = grouped.FirstOrDefault(x => x.AccountId == a.Id);
                decimal totalDebit = g?.TotalDebit ?? 0m;
                decimal totalCredit = g?.TotalCredit ?? 0m;

                if (!string.IsNullOrEmpty(search))
                {
                    if (!a.AccountName.Contains(search, StringComparison.OrdinalIgnoreCase) &&
                        !a.AccountType.Contains(search, StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                if (nonZeroOnly && totalDebit == 0m && totalCredit == 0m)
                    continue;

                vm.Rows.Add(new TrialBalanceRowVm
                {
                    AccountId = a.Id,
                    AccountName = a.AccountName,
                    AccountType = a.AccountType,
                    TotalDebit = totalDebit,
                    TotalCredit = totalCredit
                });
            }

            vm.TotalDebit = vm.Rows.Sum(r => r.TotalDebit);
            vm.TotalCredit = vm.Rows.Sum(r => r.TotalCredit);

            return View(vm);
        }

        

        // Export to PDF
        public async Task<IActionResult> ExportPdf(string? search, DateTime? fromDate, DateTime? toDate, bool nonZeroOnly = false)
        {
            var modelResult = await Index(search, fromDate, toDate, nonZeroOnly) as ViewResult;
            var vm = modelResult?.Model as TrialBalanceVm ?? new TrialBalanceVm();

            using var stream = new MemoryStream();
            var doc = new Document(PageSize.A4, 20f, 20f, 20f, 20f);
            PdfWriter.GetInstance(doc, stream);
            doc.Open();

            var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
            var normal = FontFactory.GetFont(FontFactory.HELVETICA, 10);

            doc.Add(new Paragraph("Trial Balance", titleFont));
            doc.Add(new Paragraph($"Period: {vm.FromDate:yyyy-MM-dd} to {vm.ToDate:yyyy-MM-dd}", normal));
            doc.Add(new Paragraph(" "));

            var table = new PdfPTable(3) { WidthPercentage = 100f };
            table.SetWidths(new float[] { 60f, 20f, 20f });
            table.AddCell(new PdfPCell(new Phrase("Account", normal)));
            table.AddCell(new PdfPCell(new Phrase("Debit", normal)) { HorizontalAlignment = Element.ALIGN_RIGHT });
            table.AddCell(new PdfPCell(new Phrase("Credit", normal)) { HorizontalAlignment = Element.ALIGN_RIGHT });

            foreach (var r in vm.Rows)
            {
                table.AddCell(new PdfPCell(new Phrase(r.AccountName, normal)));
                table.AddCell(new PdfPCell(new Phrase(r.TotalDebit.ToString("N2"), normal)) { HorizontalAlignment = Element.ALIGN_RIGHT });
                table.AddCell(new PdfPCell(new Phrase(r.TotalCredit.ToString("N2"), normal)) { HorizontalAlignment = Element.ALIGN_RIGHT });
            }

            // Totals
            table.AddCell(new PdfPCell(new Phrase("TOTAL", titleFont)));
            table.AddCell(new PdfPCell(new Phrase(vm.TotalDebit.ToString("N2"), titleFont)) { HorizontalAlignment = Element.ALIGN_RIGHT });
            table.AddCell(new PdfPCell(new Phrase(vm.TotalCredit.ToString("N2"), titleFont)) { HorizontalAlignment = Element.ALIGN_RIGHT });

            doc.Add(table);

            // Balanced check
            doc.Add(new Paragraph(" "));
            var balanceNote = vm.IsBalanced ? "Balanced: Total Debits = Total Credits" : "Not Balanced: investigate differences";
            doc.Add(new Paragraph(balanceNote, normal));

            doc.Close();
            return File(stream.ToArray(), "application/pdf", $"TrialBalance_{DateTime.Now:yyyyMMdd}.pdf");
        }
    }
}
