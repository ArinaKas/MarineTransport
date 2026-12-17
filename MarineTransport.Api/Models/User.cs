using MarineTransport.Api.Enums;

namespace MarineTransport.Api.Models;

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Связь учётной записи капитана с членом экипажа
    public int? CrewMemberId { get; set; }
    public CrewMember? CrewMember { get; set; }
}
