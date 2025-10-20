namespace WebAppProject.Models
{
    public class JournalEntryDetail
    {
        public int Id { get; set; }
        public int JournalEntryId { get; set; }
        public JournalEntry JournalEntry { get; set; }

        public int AccountId { get; set; }
        public ChartOfAccount Account { get; set; }

        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
    }
}
