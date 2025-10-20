using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using WebAppProject.Data;
using WebAppProject.ViewModels;


namespace WebAppProject.Controllers
{
    public class GeneralLedController : Controller
    {
        private readonly AppDbContext _context;
        public GeneralLedController(AppDbContext context) => _context = context;
        public async Task<IActionResult> Account(int accountId, DateTime? fromDate, DateTime? toDate)
        {
            var model = await BuildAccountLedgerAsync(accountId, fromDate, toDate);
            return View(model);
        }


        


        private async Task<AccountLedgerVm> BuildAccountLedgerAsync(int accountId, DateTime? fromDate, DateTime? toDate)
        {
            var account = await _context.ChartOfAccounts.FindAsync(accountId);
            if (account == null)
                throw new InvalidOperationException("Account not found.");

            DateTime from = fromDate ?? new DateTime(2000, 1, 1);
            DateTime to = toDate?.Date.AddDays(1).AddTicks(-1) ?? DateTime.MaxValue;

            var openingBalance = await _context.JournalEntryDetails
                .Where(d => d.AccountId == accountId && d.JournalEntry.Date < from)
                .SumAsync(d => (decimal?)(d.Debit - d.Credit)) ?? 0m;

            var details = await _context.JournalEntryDetails
                .Include(d => d.JournalEntry)
                .Where(d => d.AccountId == accountId && d.JournalEntry.Date >= from && d.JournalEntry.Date <= to)
                .OrderBy(d => d.JournalEntry.Date)
                .ThenBy(d => d.Id)
                .ToListAsync();

            decimal running = openingBalance;
            var entriesVm = new List<LedgerEntryVm>();

            foreach (var d in details)
            {
                running += (d.Debit - d.Credit);
                entriesVm.Add(new LedgerEntryVm
                {
                    Date = d.JournalEntry.Date,
                    Reference = d.JournalEntry.Reference,
                    Description = d.JournalEntry.Description,
                    Debit = d.Debit,
                    Credit = d.Credit,
                    RunningBalance = running
                });
            }

            return new AccountLedgerVm
            {
                AccountId = account.Id,
                AccountName = account.AccountName,
                FromDate = from,
                ToDate = to == DateTime.MaxValue ? DateTime.Now : to,
                OpeningBalance = openingBalance,
                Entries = entriesVm
            };
        }
    }
}
