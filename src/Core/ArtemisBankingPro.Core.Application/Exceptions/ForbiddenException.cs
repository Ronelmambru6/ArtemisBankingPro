namespace ArtemisBankingPro.Core.Application.Exceptions;

/// <summary>El usuario está autenticado pero su rol no permite la operación. Se responde como 403.</summary>
public class ForbiddenException(string message) : Exception(message);
