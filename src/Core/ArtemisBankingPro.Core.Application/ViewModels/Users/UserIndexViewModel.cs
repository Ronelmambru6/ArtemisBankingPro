namespace ArtemisBankingPro.Core.Application.ViewModels.Users;

public class UserIndexViewModel
{
    public IReadOnlyList<UserListItemViewModel> Users { get; set; } = [];
    public string? SelectedRole { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalRecords { get; set; }

    /// <summary>Para ocultar Editar/Activar/Inactivar en la fila del propio administrador.</summary>
    public string CurrentUserId { get; set; } = string.Empty;
}
