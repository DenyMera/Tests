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
            Abstractions[Abstracciones / IApplicationDbContext.cs]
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

### 2. CQRS & Vertical Slices (Application)
En lugar de organizar el código por capas técnicas (Controllers, Services, Repositories), lo estructuramos por **Funcionalidades de Negocio (Features)**.
Cada funcionalidad es una rebanada vertical que contiene:
1. **Command o Query**: El modelo de datos de entrada.
2. **Validator**: Validaciones de entrada de datos usando *FluentValidation*.
3. **Handler**: La lógica que procesa la entrada, interactúa con el dominio y la base de datos a través de abstracciones.
4. **Endpoint**: El contrato HTTP (POST, GET, etc.) que mapea la ruta de la Minimal API hacia el Handler correspondiente usando *MediatR*.

---

## 📝 Generación de Datos de Prueba (Seeds) con Bogus

Ubicación: `Infrastructure/Data/DbSeeder.cs`
Utiliza la biblioteca **Bogus** para generar datos de desarrollo aleatorios pero estructurados en SQLite de forma automática en el arranque de la API (en modo Development):

```csharp
public static class DbSeeder
{
    public static void Seed(ApplicationDbContext context)
    {
        if (!context.Products.Any())
        {
            var productFaker = new Faker<Product>()
                .CustomInstantiator(f => Product.Create(
                    f.Commerce.ProductName(),
                    Sku.From(f.Random.Replace("???-###-??").ToUpper()[..10]),
                    Money.Create(f.Random.Decimal(10, 2000), "USD")
                ));

            var fakeProducts = productFaker.Generate(20);
            context.Products.AddRange(fakeProducts);
        }

        if (!context.Users.Any())
        {
            var userFaker = new Faker<User>()
                .CustomInstantiator(f => User.Create(
                    f.Name.FirstName(),
                    f.Name.LastName(),
                    Email.From(f.Internet.Email())
                ));

            var fakeUsers = userFaker.Generate(20);
            context.Users.AddRange(fakeUsers);
        }

        context.SaveChanges();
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
