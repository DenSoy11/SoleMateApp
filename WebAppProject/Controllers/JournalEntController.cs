using System.Reflection.Metadata;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using WebAppProject.Data;


namespace WebAppProject.Controllers
{
    public class JournalEntController : Controller
    {
        private readonly AppDbContext _context;

        public JournalEntController(AppDbContext context)
        {
            _context = context;
        }

        // 📜 List all journal entries
        public async Task<IActionResult> Index(string? search, DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.JournalEntries
                .Include(j => j.Details)
                .ThenInclude(d => d.Account)
                .AsQueryable();

            // 🔍 Filtering
            if (!string.IsNullOrEmpty(search))
                query = query.Where(j => j.Reference.Contains(search) || j.Description.Contains(search));

            if (fromDate.HasValue)
                query = query.Where(j => j.Date >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(j => j.Date <= toDate.Value);

            var entries = await query.OrderByDescending(j => j.Date).ToListAsync();

            ViewBag.Search = search;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            return View(entries);
        }

        


        // 📘 Export to PDF
        public async Task<IActionResult> ExportPDF()
        {
            var entries = await _context.JournalEntries
                .Include(j => j.Details)
                .ThenInclude(d => d.Account)
                .ToListAsync();

            using var stream = new MemoryStream();
            var doc = new iTextSharp.text.Document(PageSize.A4, 20f, 20f, 20f, 20f);
            PdfWriter.GetInstance(doc, stream);
            doc.Open();

            var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
            var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10);

            doc.Add(new Paragraph("Journal Entries Report", titleFont));
            doc.Add(new Paragraph("Generated on: " + DateTime.Now.ToString("MMMM dd, yyyy"), normalFont));
            doc.Add(new Paragraph(" "));

            foreach (var entry in entries)
            {
                doc.Add(new Paragraph($"Reference: {entry.Reference} ({entry.Date:MM/dd/yyyy})", titleFont));
                doc.Add(new Paragraph($"Description: {entry.Description}", normalFont));
                doc.Add(new Paragraph(" "));

                var table = new PdfPTable(3) { WidthPercentage = 100 };
                table.AddCell("Account");
                table.AddCell("Debit");
                table.AddCell("Credit");

                foreach (var d in entry.Details)
                {
                    table.AddCell(d.Account.AccountName);
                    table.AddCell(d.Debit.ToString("N2"));
                    table.AddCell(d.Credit.ToString("N2"));
                }

                doc.Add(table);
                doc.Add(new Paragraph(" "));
            }

            doc.Close();

            return File(stream.ToArray(), "application/pdf", "JournalEntries.pdf");
        }

        // 📄 View details
        public async Task<IActionResult> Details(int id)
        {
            var entry = await _context.JournalEntries
                .Include(j => j.Details)
                .ThenInclude(d => d.Account)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (entry == null)
                return NotFound();

            return View(entry);
        }
    }
}
