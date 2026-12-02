# Tickets

Aplicación web para levantar, revisar, asignar y atender tickets.
ASP.NET Core MVC · .NET 9 · EF Core 9 · SQL Server · login LDAP.

La explicación completa (por qué está hecho así y plan de trabajo) está en
[`../../09-aspnet-tickets.md`](../../09-aspnet-tickets.md).

## Estructura

```
src/
  Tickets.Domain/          Entidades y reglas (Ticket, Usuario, Area, MovimientoTicket, Evidencia)
  Tickets.Application/     Servicios (casos de uso) + interfaces de repositorios/LDAP/almacén
  Tickets.Infrastructure/  EF Core (DbContext, configuraciones, migraciones), repositorios, LDAP, disco
  Tickets.Web/             MVC: controllers, vistas, login con cookie, proceso de vencimientos
tests/
  Tickets.Tests/           xUnit: dominio, validación de archivos, servicio con EF InMemory
sql/001-inicial.sql        Script idempotente de la migración (para el DBA)
```

Dependencias: `Web → Infrastructure → Application → Domain`. El dominio no conoce EF ni ASP.NET.

## Requisitos

- SDK de .NET 9 o posterior (el SDK 11 compila `net9.0` sin problema).
- **Runtime de ASP.NET Core 9** para ejecutar. Sin él: `export DOTNET_ROLL_FORWARD=Major` (usa el runtime instalado; solo para el laboratorio).
- SQL Server (en el laboratorio: contenedor `sql-practica` de la guía 08).

## Primera vez

```bash
cd proyectos/Tickets
dotnet tool restore                      # instala dotnet-ef 9 (local al repo)

# Cadena de conexión: fuera del código, en user-secrets
read -s "SA_PASSWORD?Contraseña para sa: "; echo
dotnet user-secrets --project src/Tickets.Web set "ConnectionStrings:Tickets" \
  "Server=localhost,1433;Database=TicketsDb;User Id=sa;Password=$SA_PASSWORD;TrustServerCertificate=True"

dotnet test
dotnet run --project src/Tickets.Web     # en Development aplica migraciones y crea usuarios de prueba
```

Usuarios de prueba (Development, `Ldap:UsarFalso=true`, cualquier contraseña no vacía):
`creador1`, `revisor1`, `ejecutor1` (Sistemas), `ejecutor2` (Mantenimiento).

## Migraciones

```bash
dotnet ef migrations add <Nombre> -p src/Tickets.Infrastructure -s src/Tickets.Web -o Datos/Migraciones
dotnet ef database update            -p src/Tickets.Infrastructure -s src/Tickets.Web
dotnet ef migrations script --idempotent -p src/Tickets.Infrastructure -s src/Tickets.Web -o sql/00X-nombre.sql
```

## Configuración (`appsettings.json`)

| Sección | Clave | Para qué |
|---|---|---|
| `Tickets` | `HorasCaducidad` | Horas para cerrar un ticket desde que se abre/reabre (24) |
| `Evidencias` | `TamanoMaximoBytes`, `MaximoPorTicket`, `ExtensionesPermitidas` | Reglas de archivos |
| `Almacen` | `Carpeta` | Dónde se guardan los archivos (fuera de `wwwroot`) |
| `Ldap` | `Servidor`, `Puerto`, `UsarSsl`, `FormatoBind`, `BaseBusqueda` | Directorio de la empresa |
| `Ldap` | `UsarFalso` | Solo Development; en otro entorno la app no arranca si está en `true` |
