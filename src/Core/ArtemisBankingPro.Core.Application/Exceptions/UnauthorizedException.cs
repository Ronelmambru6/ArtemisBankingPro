namespace ArtemisBankingPro.Core.Application.Exceptions;

/// <summary>Credenciales inválidas o cuenta inactiva al autenticar. Se responde como 401.</summary>
public class UnauthorizedException(string message) : Exception(message);
