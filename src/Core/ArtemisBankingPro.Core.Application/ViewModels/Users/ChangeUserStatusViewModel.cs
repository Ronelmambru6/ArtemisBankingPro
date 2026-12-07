namespace ArtemisBankingPro.Core.Application.ViewModels.Users;

public class ChangeUserStatusViewModel
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public string ConfirmationMessage => IsActive
        ? "¿Está seguro que desea inactivar este usuario?"
        : "¿Está seguro que desea activar este usuario?";
}
