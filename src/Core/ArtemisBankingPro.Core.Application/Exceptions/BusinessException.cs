namespace ArtemisBankingPro.Core.Application.Exceptions;

/// <summary>Regla de negocio incumplida (p. ej. "saldo insuficiente"). Se responde como 400.</summary>
public class BusinessException(string message) : Exception(message);
