namespace ArtemisBankingPro.Core.Application.Exceptions;

/// <summary>El recurso solicitado no existe. Se responde como 404.</summary>
public class NotFoundException(string message) : Exception(message);
