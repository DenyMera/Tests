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
            ValueObjects[Objetos de Valor / Sku.cs, Money.cs, MoneyAmount.cs, Currency.cs, Email.cs]
            CommonD[Bases de Dominio / Entity.cs]
        end

        subgraph Application [2. Aplicación - Lógica de Negocio]
            subgraph Features [Features - Vertical Slices]
                subgraph ProductsFeatures [Products]
                    CreateProduct[CreateProduct.cs]
                    GetProduct[GetProduct.cs]
                end
                subgraph UsersFeatures [Users]
                    CreateUser[CreateUser.cs]
                    GetUser[GetUser.cs]
                    ListUsers[ListUsers.cs]
                end
            end
        end

        subgraph Infrastructure [3. Infraestructura - Implementaciones]
            Data[Datos - ApplicationDbContext.cs, Configurations, DbSeeder.cs]
            ApiInfra[Api - DependencyInjection.cs]
        end
    end

    %% Relaciones
    Features --> Domain
    Features --> Data
```

---

## 🛠️ Conceptos Clave Implementados

### 1. Dominio (Domain)
- **Entidades (`Entity`)**: Objetos con una identidad única (`Id`). Contiene campos altamente reutilizables y delegados del ciclo de vida del negocio. No heredan ni administran lógica de bases de datos directamente.
- **Objetos de Valor (Vogen)**: Los objetos de valor se generan utilizando la biblioteca **Vogen** (`[ValueObject<T>]`). Esto elimina la necesidad de escribir una clase base `ValueObject` manual y automatiza la igualdad estructural, la inmutabilidad y la validación.
  - `Sku` (string): Sku del producto (exactamente 10 caracteres).
  - `Email` (string): Dirección de correo con validación regex interna.
  - `MoneyAmount` (decimal): Monto monetario no negativo.
  - `Currency` (string): Moneda ISO (exactamente 3 caracteres).
  - `Money` (record): Estructura compuesta inmutable que agrupa `MoneyAmount` y `Currency`.

### 2. CQRS, Controladores & Vertical Slices (Application)
En lugar de organizar el código por capas técnicas (Controllers, Services, Repositories), lo estructuramos por **Funcionalidades de Negocio (Features)**.
Cada funcionalidad es una rebanada vertical que contiene:
1. **Command o Query**: El modelo de datos de entrada.
2. **Validator**: Validaciones de entrada de datos usando *FluentValidation*.
3. **Handler**: La lógica que procesa la entrada, interactúa con el dominio y la base de datos inyectando directamente el DbContext (**`ApplicationDbContext`**).
4. **Controller**: Una clase controladora estándar (`[ApiController]`) definida en el mismo archivo del slice. ASP.NET Core mapea y enruta automáticamente estas rutas usando `app.MapControllers()` sin registros reflection manuales.

---

## 📝 Código de Ejemplo (Slices con DbContext directo)

### Obtención Paginada y Validada de Usuarios (`ListUsers.cs`)
Ubicación: `Application/Features/Users/ListUsers.cs`
Este archivo encapsula toda la funcionalidad (Query, Validator, Handler y Controller) para listar de forma paginada y validar los parámetros de entrada:

```csharp
public static class ListUsers
{
    // 1. Query (CQRS)
    public record Query(int Page = 1, int PageSize = 10) : IRequest<Response>;

    public record Response(List<UserDto> Items, int TotalCount);
    public record UserDto(Guid Id, string FirstName, string LastName, string Email);

    // 2. Validador (FluentValidation)
    public class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(x => x.Page).GreaterThan(0).WithMessage("La página debe ser mayor a 0.");
            RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("El tamaño de página debe estar entre 1 y 100.");
        }
    }

    // 3. Manejador (Handler)
    internal sealed class Handler : IRequestHandler<Query, Response>
    {
        private readonly ApplicationDbContext _context;
        public Handler(ApplicationDbContext context) => _context = context;

        public async Task<Response> Handle(Query request, CancellationToken cancellationToken)
        {
            var query = _context.Users.AsNoTracking();
            var totalCount = await query.CountAsync(cancellationToken);
            var items = await query
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(u => new UserDto(u.Id, u.FirstName, u.LastName, u.Email.Value))
                .ToListAsync(cancellationToken);

            return new Response(items, totalCount);
        }
    }
}

// 4. Controlador (Controller)
[ApiController]
public class ListUsersController : ControllerBase
{
    private readonly ISender _sender;
    public ListUsersController(ISender sender) => _sender = sender;

    [HttpGet("api/users")]
    public async Task<IActionResult> List([FromQuery] int? page, [FromQuery] int? pageSize)
    {
        var query = new ListUsers.Query(page ?? 1, pageSize ?? 10);
        var validator = new ListUsers.Validator();
        var validationResult = await validator.ValidateAsync(query);

        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _sender.Send(query);
        return Ok(result);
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

#### Listar Usuarios Paginado (Bogus Seeds ya incluidos)
```http
GET https://localhost:7082/api/users?page=1&pageSize=10
```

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
