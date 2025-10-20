using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAppProject.Models
{
    public class Employee
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public AppUser User { get; set; }



        
        

        public DateTime DateHired { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;

        public string ContactNumber { get; set; }
    }
}   
