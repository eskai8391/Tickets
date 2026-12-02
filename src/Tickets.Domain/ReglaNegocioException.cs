namespace Tickets.Domain;

/// <summary>
/// Se lanza cuando una operación viola una regla de negocio
/// (transición de estado inválida, dato faltante, usuario sin permiso para esa acción).
/// El mensaje es apto para mostrarse al usuario.
/// </summary>
public class ReglaNegocioException(string mensaje) : Exception(mensaje);
