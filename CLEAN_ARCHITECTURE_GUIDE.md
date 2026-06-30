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

A continuación se muestra la organización completa de la solución, incluyendo las nuevas slices de Actualización y Eliminación (Soft Delete) junto a sus respectivas suites de tests:

```mermaid
graph TD
    subgraph Solution [Solución Api.slnx]
        ApiAppHost[Api.AppHost - Orquestación App Principal]
        ApiProject[Api - Web API Principal]
        ApiTestsAppHost[Api.Tests.AppHost - Orquestación para Tests]
        subgraph ApiTests [Api.Tests - Pruebas de Integración]
            Setup[Setup - Configuración e Inicializadores]
            Factories[Factories - Generadores de Datos Fake Bogus]
            subgraph FeaturesTests [Features - Pruebas de Slices]
                CreateUserTests[CreateUserTests.cs - Comandos Creación]
                UpdateUserTests[UpdateUserTests.cs - Comandos Actualización]
                DeleteUserTests[DeleteUserTests.cs - Soft Delete]
                GetUserTests[GetUserTests.cs - Consultas Unitarias]
                ListUsersTests[ListUsersTests.cs - Consultas Paginadas]
            end
        end
    end

    ApiTests --> ApiProject
    ApiTests --> ApiTestsAppHost
```

### Detalle de Carpetas de `Api.Tests`:
1. **`Setup/`**: Contiene la lógica de inicialización global de Aspire ([TestInitializer.cs](file:///C:/Users/denym/Desktop/Tests/Api.Tests/Setup/TestInitializer.cs)) y el cargador base de base de datos y factory ([FeatureTestBase.cs](file:///C:/Users/denym/Desktop/Tests/Api.Tests/Setup/FeatureTestBase.cs)).
2. **`Factories/`**: Contiene generadores de datos de prueba aislados usando **Bogus** ([UserFactory.cs](file:///C:/Users/denym/Desktop/Tests/Api.Tests/Factories/UserFactory.cs)).
3. **`Features/`**: Contiene las clases de pruebas de negocio reales organizadas por rebanadas de negocio.

---

## 💾 Soporte de Eliminación Lógica (Soft Delete)

Para evitar la pérdida física de información en base de datos, los registros de usuario son marcados mediante eliminación lógica:

1. **Entidad `User`:** Contiene una propiedad `IsDeleted` y un método `.Delete()` para marcar el estado.
2. **Filtro de Consulta Global (EF Core):** En `UserConfiguration.cs` se ha configurado `builder.HasQueryFilter(u => !u.IsDeleted)`. De este modo, cualquier consulta de EF Core filtrará automáticamente los usuarios eliminados de manera implícita, a menos que se use explícitamente `.IgnoreQueryFilters()`.

---

## 🧪 Estrategia de Pruebas CRUD (`Api.Tests`)

El proyecto `Api.Tests` verifica el ciclo completo del CRUD a través del pipeline de MediatR y de llamadas HTTP con WebApplicationFactory, garantizando el comportamiento de las nuevas slices:

### 1. Pruebas de Actualización (`UpdateUserTests.cs`)
Ubicación: [UpdateUserTests.cs](file:///C:/Users/denym/Desktop/Tests/Api.Tests/Features/Users/UpdateUserTests.cs)
- **Modificación Exitosa:** Verifica que al enviar valores válidos a `PUT /api/users/{id}`, los datos en base de datos cambian.
- **Control de Conflictos:** Si se intenta actualizar el email a uno ya ocupado por otro usuario activo, se retorna un código `409 Conflict`.
- **Validaciones:** Se evalúan formatos de email inválidos y cadenas vacías a nivel del FluentValidator.

### 2. Pruebas de Eliminación Lógica (`DeleteUserTests.cs`)
Ubicación: [DeleteUserTests.cs](file:///C:/Users/denym/Desktop/Tests/Api.Tests/Features/Users/DeleteUserTests.cs)
- **Eliminación Exitosa:** Al llamar a `DELETE /api/users/{id}`, se retorna un código `204 NoContent`.
- **Persistencia Física:** Mediante `.IgnoreQueryFilters()`, el test valida que el registro del usuario sigue existiendo físicamente en base de datos pero con la bandera `IsDeleted = true`.
- **Efecto de Filtro:** Valida que llamadas subsecuentes a obtener usuario (`GET /api/users/{id}`) o listar usuarios ya no devuelven al usuario eliminado.

---

## 🚀 Cómo Ejecutar

### Ejecutar las Pruebas
Asegúrate de tener Docker corriendo y ejecuta:
```bash
dotnet test
```

### Ejecutar la API Localmente
```bash
dotnet run --project Api/Api.csproj
```
