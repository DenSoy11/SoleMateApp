namespace WebAppProject.ViewModels.Reports
{
    public class SalesOverTimeVM
    {
        public DateTime Date { get; set; }
        public decimal Total { get; set; }
    }

    public class TopProductVM
    {
        public string Product { get; set; }
        public int Quantity { get; set; }
    }

    public class InventoryLevelVM
    {
        public string Name { get; set; }
        public int Stock { get; set; }
    }
}
