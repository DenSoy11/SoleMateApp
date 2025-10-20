using Microsoft.AspNetCore.Identity;

namespace WebAppProject.Models
{
    public class Users : IdentityUser
    {
        public string Fullname { get; set; }
    }
}
