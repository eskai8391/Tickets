namespace Tickets.Domain;

public class Area
{
    private Area() { } // EF Core

    public Area(string nombre)
    {
        Nombre = nombre;
        Activa = true;
    }

    public int Id { get; private set; }
    public string Nombre { get; private set; } = "";
    public bool Activa { get; private set; }
}
