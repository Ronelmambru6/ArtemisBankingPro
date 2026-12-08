namespace ArtemisBankingPro.Core.Application.Exceptions;

/// <summary>La operación choca con el estado actual (p. ej. cliente de alto riesgo). Se responde como 409.</summary>
public class ConflictException(string message) : Exception(message);
