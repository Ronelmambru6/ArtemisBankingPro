namespace ArtemisBankingPro.Core.Domain.Constants;

/// <summary>Mensajes de seguridad de la Web App (issue #8), exactos según el documento funcional.</summary>
public static class SecurityMessages
{
    /// <summary>Usuario no autenticado que intenta entrar a una ruta protegida.</summary>
    public const string NotAuthenticated = "No tiene permiso para acceder a esta sección.";

    /// <summary>Pantalla de Acceso denegado (usuario autenticado sin el rol requerido).</summary>
    public const string AccessDenied = "No posee permisos para acceder a esta sección.";

    // ---- Web API (JWT) ----

    /// <summary>401: sin token, token inválido o expirado.</summary>
    public const string ApiUnauthorized = "No tiene autorización para acceder a este recurso.";

    /// <summary>403: autenticado pero sin el rol requerido.</summary>
    public const string ApiForbidden = "Acceso denegado. No tiene permisos para utilizar este recurso.";

    public const string ApiInactiveAccount = "Su cuenta se encuentra inactiva. Debe activar su cuenta antes de iniciar sesión.";
    public const string ApiInvalidCredentials = "Los datos de acceso son inválidos.";
}
