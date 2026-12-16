namespace Ecommerce.SharedKernel;

/// <summary>Se lanza cuando se intenta violar una regla del dominio (por ejemplo, reservar más stock del disponible).</summary>
public class DomainException(string message) : Exception(message);

/// <summary>Se lanza cuando un recurso solicitado no existe.</summary>
public class NotFoundException(string message) : Exception(message);
