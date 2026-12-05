namespace ArtemisBankingPro.Core.Application.Dtos.Email;

public class EmailRequestDto
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;

    /// <summary>Cuerpo en HTML.</summary>
    public string Body { get; set; } = string.Empty;
}
