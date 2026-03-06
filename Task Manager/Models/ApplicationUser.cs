using Microsoft.AspNetCore.Identity;

namespace Task_Manager.Models;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
    public DateTime CreatedAt { get; set; }
}
