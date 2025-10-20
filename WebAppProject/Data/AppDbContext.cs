using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using WebAppProject.Models;
using Microsoft.EntityFrameworkCore;

namespace WebAppProject.Data
{
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }

        public DbSet<Product> Products { get; set; }

        public DbSet<Inventory> Inventory { get; set; }

        public DbSet<Supplier> Suppliers { get; set; }

        public DbSet<PendingOrder> PendingOrders { get; set; }

        public DbSet<Purchase> Purchases { get; set; }
        public DbSet<PurchaseItem> PurchaseItems { get; set; }


        public DbSet<Sale> Sales { get; set; }
        public DbSet<SaleItem> SaleItems { get; set; }

        public DbSet<PendingAccount> PendingAccounts { get; set; }
        public DbSet<Employee> Employees { get; set; }

        public DbSet<AuditLog> AuditLogs { get; set; }

        public DbSet<AccountsReceivable> AccountsReceivables { get; set; }
        public DbSet<AccountsPayable> AccountsPayables { get; set; }

        public DbSet<JobPosition> JobPositions { get; set; }
        public DbSet<LeaveRequest> LeaveRequests { get; set; }
        public DbSet<Payroll> Payrolls { get; set; }

        public DbSet<AccountingAccount> AccountingAccounts { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<TransactionDetail> TransactionDetails { get; set; }

        public DbSet<Payment> Payments { get; set; }
        public DbSet<FinancialReport> FinancialReports { get; set; }

        public DbSet<ChartOfAccount> ChartOfAccounts { get; set; }
        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<JournalEntryDetail> JournalEntryDetails { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // Keep Identity configurations

            // Seed the chart of accounts
            modelBuilder.Entity<AccountingAccount>().HasData(
                new AccountingAccount { AccountingAccountId = 1, AccountCode = "1010", AccountName = "Cash", AccountType = "Asset" },
                new AccountingAccount { AccountingAccountId = 2, AccountCode = "1020", AccountName = "Bank", AccountType = "Asset" },
                new AccountingAccount { AccountingAccountId = 3, AccountCode = "1200", AccountName = "Accounts Receivable", AccountType = "Asset" },
                new AccountingAccount { AccountingAccountId = 4, AccountCode = "2000", AccountName = "Accounts Payable", AccountType = "Liability" },
                new AccountingAccount { AccountingAccountId = 5, AccountCode = "4000", AccountName = "Sales Revenue", AccountType = "Revenue" },
                new AccountingAccount { AccountingAccountId = 6, AccountCode = "5000", AccountName = "Cost of Goods Sold", AccountType = "Expense" },
                new AccountingAccount { AccountingAccountId = 7, AccountCode = "6000", AccountName = "Inventory", AccountType = "Asset" }
            );
        }
    }
}
