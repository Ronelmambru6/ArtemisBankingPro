namespace ArtemisBankingPro.Core.Domain.Constants;

/// <summary>Mensajes de seguridad de la Web App (issue #8), exactos según el documento funcional.</summary>
public static class SecurityMessages
{
    /// <summary>Usuario no autenticado que intenta entrar a una ruta protegida.</summary>
    public const string NotAuthenticated = "No tiene permiso para acceder a esta sección.";

    /// <summary>Pantalla de Acceso denegado (usuario autenticado sin el rol requerido).</summary>
    public const string AccessDenied = "No posee permisos para acceder a esta sección.";
}
