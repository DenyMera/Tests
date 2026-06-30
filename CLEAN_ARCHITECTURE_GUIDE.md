# Guía de Clean Architecture & Vertical Slices (Un Solo Proyecto API)

Esta guía detalla la implementación de **Clean Architecture** estructurada mediante **Vertical Slices (Rebanadas Verticales)** y **CQRS (Command Query Responsibility Segregation)** utilizando un único proyecto Web API en .NET 10.

---

## 📌 ¿Por qué un solo proyecto?

En la Clean Architecture tradicional, es común crear proyectos separados en la solución (`.Domain`, `.Application`, `.Infrastructure`, `.Api`). Sin embargo, en aplicaciones medianas y modernas, esto puede generar sobrecarga de proyectos, dependencias redundantes y lentitud en la compilación.

Utilizar **un solo proyecto** organizado por carpetas con una estricta separación de espacios de nombres (namespaces) nos da:
- **Mayor cohesión**: Todo el código de una característica (slice) reside en el mismo lugar.
- **Menor fricción**: No es necesario saltar entre múltiples proyectos ni administrar referencias complejas de proyectos de Visual Studio.
- **Compilación más rápida** y configuración más simple.

---

## 🗂️ Estructura del Proyecto

A continuación se muestra cómo se organiza el proyecto `Api`, incluyendo los módulos de `Product` (Producto) y `User` (Usuario):

```mermaid
graph TD
    subgraph Api [Proyecto Api]
        subgraph Domain [1. Dominio - Sin dependencias externas]
            Entities[Entidades / Product.cs, User.cs]
            ValueObjects[Objetos de Valor / Sku.cs, Money.cs, Email.cs]
            CommonD[Bases de Dominio / Entity.cs, ValueObject.cs]
        end

        subgraph Application [2. Aplicación - Lógica de Negocio]
            Abstractions[Abstracciones / IApplicationDbContext.cs]
            subgraph Features [Features - Vertical Slices]
                subgraph ProductsFeatures [Products]
                    CreateProduct[CreateProduct.cs]
                    GetProduct[GetProduct.cs]
                end
                subgraph UsersFeatures [Users]
                    CreateUser[CreateUser.cs]
                    GetUser[GetUser.cs]
                end
            end
        end

        subgraph Infrastructure [3. Infraestructura - Implementaciones]
            Data[Datos - ApplicationDbContext.cs, Configurations]
            ApiInfra[Api - IEndpoint.cs, DependencyInjection.cs]
        end
    end

    %% Relaciones
    Features --> Domain
    Features --> Abstractions
    Data --> Abstractions
    Data --> Domain
    ApiInfra --> Features
```

### Detalle de Carpetas:
1. **`Domain/`**: Contiene la lógica del negocio pura, entidades, objetos de valor y reglas de negocio. No depende de ningún paquete externo ni base de datos.
2. **`Application/`**: Contiene la lógica de aplicación. Aquí se encuentra la interfaz del contexto de base de datos (`IApplicationDbContext`) y las **Features** organizadas como Vertical Slices.
3. **`Infrastructure/`**: Contiene la infraestructura técnica.
   - **`Data/`**: Implementación de Entity Framework Core (`ApplicationDbContext`), configuraciones y migraciones.
   - **`Api/`**: Infraestructura de comunicación externa, enrutamiento dinámico de Minimal APIs, etc.
   - **`DependencyInjection.cs`**: Registro central de servicios en el contenedor de dependencias de .NET.

---

## 🛠️ Conceptos Clave Implementados

### 1. Dominio (Domain)
- **Entidades (`Entity`)**: Objetos con una identidad única (`Id`). Tienen estado mutable controlado a través de métodos que encapsulan las reglas de negocio.
- **Objetos de Valor (`ValueObject`)**: No tienen identidad. Dos objetos de valor con las mismas propiedades se consideran iguales. Son inmutables. En el proyecto se incluyeron:
  - `Sku`: Representa un Stock Keeping Unit con validación de 10 caracteres.
  - `Money`: Representa un valor monetario compuesto de `Amount` (cantidad) y `Currency` (moneda).
  - `Email`: Representa un correo electrónico estructurado con validación de expresiones regulares.

### 2. CQRS & Vertical Slices (Application)
En lugar de organizar el código por capas técnicas (Controllers, Services, Repositories), lo estructuramos por **Funcionalidades de Negocio (Features)**.
Cada funcionalidad es una rebanada vertical que contiene:
1. **Command o Query**: El modelo de datos de entrada.
2. **Validator**: Validaciones de entrada de datos usando *FluentValidation*.
3. **Handler**: La lógica que procesa la entrada, interactúa con el dominio y la base de datos a través de abstracciones.
4. **Endpoint**: El contrato HTTP (POST, GET, etc.) que mapea la ruta de la Minimal API hacia el Handler correspondiente usando *MediatR*.

### 3. Autoregistro de Endpoints (Infrastructure)
Para evitar acoplamiento y mantenimiento manual en el archivo `Program.cs`, implementamos la interfaz `IEndpoint`:

```csharp
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
```

Cada feature define su endpoint interno implementando esta interfaz. Al iniciar la aplicación, un método de extensión busca por reflexión todas las clases que implementan `IEndpoint` y las registra automáticamente:

```csharp
app.MapEndpoints();
```

---

## 📝 Código de Ejemplo (Slices y Dominio)

### Creación de un Usuario (`CreateUser.cs`)
Ubicación: `Application/Features/Users/CreateUser.cs`
Este archivo encapsula la funcionalidad completa para crear un nuevo usuario validando el correo electrónico y asegurando que sea único en la base de datos:

```csharp
public static class CreateUser
{
    // 1. Comando (CQRS)
    public record Command(string FirstName, string LastName, string Email) : IRequest<Guid>;

    // 2. Validador (FluentValidation)
    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
            RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
            RuleFor(x => x.Email).NotEmpty().Must(email => Email.Create(email) is not null)
                .WithMessage("El formato del correo electrónico es inválido.");
        }
    }

    // 3. Manejador (Handler)
    internal sealed class Handler : IRequestHandler<Command, Guid>
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context) => _context = context;

        public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
        {
            var email = Email.Create(request.Email) ?? throw new ArgumentException("Email inválido");

            // Validar unicidad
            var emailExists = await _context.Users.AnyAsync(u => u.Email == email, cancellationToken);
            if (emailExists)
            {
                throw new InvalidOperationException("El correo electrónico ya está registrado.");
            }

            var user = User.Create(request.FirstName, request.LastName, email);

            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken);

            return user.Id;
        }
    }

    // 4. Endpoint (Minimal API)
    public class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/users", async (Command command, ISender sender) =>
            {
                try
                {
                    var result = await sender.Send(command);
                    return Results.Created($"/api/users/{result}", result);
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Conflict(new { error = ex.Message });
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            })
            .WithName("CreateUser");
        }
    }
}
```

---

## 🚀 Cómo Probar la API

La aplicación viene configurada con una base de datos **SQLite en memoria/archivo local** auto-generada para desarrollo (`cleanarch.db`).

### 1. Iniciar la Aplicación
Ejecuta el siguiente comando en la terminal dentro del directorio `Api/`:
```bash
dotnet run
```

### 2. Probar Endpoints con HTTP (cURL o Http Client)
Puedes usar el archivo `Api.http` para realizar pruebas rápidas en tu editor:

#### Crear un Usuario
```http
POST https://localhost:7082/api/users
Content-Type: application/json

{
  "firstName": "Juan",
  "lastName": "Pérez",
  "email": "juan.perez@example.com"
}
```

#### Obtener un Usuario
```http
GET https://localhost:7082/api/users/{ID_DEL_USUARIO}
```

---

> [!NOTE]
> **Diseño Extensible**: Si en el futuro necesitas migrar a una arquitectura multi-proyecto por requerimientos de la organización, la separación de namespaces actual (`Api.Domain`, `Api.Application`, `Api.Infrastructure`) te permitirá separar los archivos en proyectos individuales en menos de 10 minutos sin necesidad de reescribir código de negocio.
