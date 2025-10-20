namespace WebAppProject.ViewModels
{
    public class EmployeeViewModel
    {
        public int Id { get; set; }

        public string UserId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public DateTime DateHired { get; set; }
        public bool IsActive { get; set; }
        public string ContactNumber { get; set; }
    }
}
