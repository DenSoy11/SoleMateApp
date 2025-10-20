using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Services
{
    public class AccountingService
    {
        private readonly AppDbContext _context;

        public AccountingService(AppDbContext context)
        {
            _context = context;
        }

        public async Task CreateSaleJournalEntry(Sale sale, decimal totalCOGS)
        {
            var journal = new JournalEntry
            {
                Date = sale.Date,
                Reference = $"SALE-{sale.Id}",
                Description = $"Sale transaction ({sale.PaymentMethod})",
                Details = new List<JournalEntryDetail>()
            };

            // 🔍 Find accounts
            var cash = await _context.ChartOfAccounts.FirstOrDefaultAsync(a => a.AccountName == "Cash");
            var ar = await _context.ChartOfAccounts.FirstOrDefaultAsync(a => a.AccountName == "Accounts Receivable");
            var sales = await _context.ChartOfAccounts.FirstOrDefaultAsync(a => a.AccountName == "Sales Revenue");
            var cogs = await _context.ChartOfAccounts.FirstOrDefaultAsync(a => a.AccountName == "Cost of Goods Sold");
            var inventory = await _context.ChartOfAccounts.FirstOrDefaultAsync(a => a.AccountName == "Inventory");

            // ⚠️ Validate that all accounts exist
            if (cash == null || ar == null || sales == null || cogs == null || inventory == null)
            {
                throw new InvalidOperationException("⚠️ One or more Chart of Accounts are missing. Please seed them first.");
            }

            // 💰 Debit/Credit Logic
            if (sale.PaymentMethod == "Cash" || sale.PaymentMethod == "PayMongo")
            {
                journal.Details.Add(new JournalEntryDetail { Account = cash, Debit = sale.TotalAmount });
            }
            else if (sale.PaymentMethod == "Credit")
            {
                journal.Details.Add(new JournalEntryDetail { Account = ar, Debit = sale.TotalAmount });
            }

            journal.Details.Add(new JournalEntryDetail { Account = sales, Credit = sale.TotalAmount });
            journal.Details.Add(new JournalEntryDetail { Account = cogs, Debit = totalCOGS });
            journal.Details.Add(new JournalEntryDetail { Account = inventory, Credit = totalCOGS });

            _context.JournalEntries.Add(journal);
            await _context.SaveChangesAsync();
        }
    }
}
