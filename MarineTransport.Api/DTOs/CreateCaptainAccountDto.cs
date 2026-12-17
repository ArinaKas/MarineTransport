namespace MarineTransport.Api.DTOs;

public class CreateCaptainAccountDto
{
    public int CrewMemberId { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
