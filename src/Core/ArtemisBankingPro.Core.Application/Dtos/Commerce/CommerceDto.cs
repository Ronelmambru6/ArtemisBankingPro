namespace ArtemisBankingPro.Core.Application.Dtos.Commerce;

public class CommerceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Rnc { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? UserId { get; set; }
    public DateTime CreatedAt { get; set; }
}
