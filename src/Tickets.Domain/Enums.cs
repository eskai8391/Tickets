namespace Tickets.Domain;

public enum Rol
{
    Creador = 1,   // levanta tickets
    Revisor = 2,   // revisa y asigna al área
    Ejecutor = 3   // atiende los tickets de su área
}

public enum EstadoTicket
{
    Abierto = 1,     // recién creado o reabierto: espera que el revisor lo asigne
    Asignado = 2,    // el revisor lo mandó a un área
    EnProgreso = 3,  // un ejecutor del área lo tomó
    Cerrado = 4
}

public enum TipoMovimiento
{
    Creado = 1,
    AsignadoArea = 2,
    Tomado = 3,
    Cerrado = 4,
    Reabierto = 5,
    Vencido = 6,
    EvidenciaAgregada = 7
}
