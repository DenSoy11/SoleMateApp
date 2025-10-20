using System.ComponentModel.DataAnnotations;

namespace WebAppProject.Models
{
    public class PendingAccount
    {
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Username { get; set; }

        [Required]
        public string Password { get; set; }

        [Required]
        public string RoleRequested { get; set; }

        public DateTime DateRegistered { get; set; } = DateTime.Now;

        public string Status { get; set; } = "Pending";
    }
}
