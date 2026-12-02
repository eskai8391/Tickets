namespace Tickets.Application;

/// <summary>El recurso no existe o el usuario no tiene permiso de verlo (para no revelar que existe).</summary>
public class NoEncontradoException(string mensaje) : Exception(mensaje);
