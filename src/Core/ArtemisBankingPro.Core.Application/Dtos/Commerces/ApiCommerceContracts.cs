namespace ArtemisBankingPro.Core.Application.Dtos.Commerces;

// ---------------- Datos internos ----------------

public class ApiCommerceDto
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

public class ApiCommerceDataDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Rnc { get; set; } = string.Empty;
}

public enum ApiCommerceConflict { None, Rnc, Email }

// ---------------- Respuestas (JSON del documento) ----------------

public class CommerceListItemResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Rnc { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasAssociatedUser { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CommerceAssociatedUserResponse
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class CommerceDetailResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Rnc { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public CommerceAssociatedUserResponse? AssociatedUser { get; set; }
}

public class CreatedCommerceResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Rnc { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ---------------- Cuerpos de las solicitudes ----------------

public class CommerceRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Rnc { get; set; }
}

public class ChangeCommerceStatusRequest
{
    public bool? Status { get; set; }
}
