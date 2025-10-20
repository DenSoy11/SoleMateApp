namespace WebAppProject.Models
{
    public class JournalEntry
    {
        public int Id { get; set; }
        public DateTime Date { get; set; } = DateTime.Now;
        public string Reference { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public ICollection<JournalEntryDetail> Details { get; set; } = new List<JournalEntryDetail>();
    }
}
