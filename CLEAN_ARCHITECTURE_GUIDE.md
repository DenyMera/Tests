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

A continuación se muestra cómo se organiza la solución, incluyendo el proyecto de pruebas de integración, su AppHost dedicado y la separación entre configuración, fábricas de datos y pruebas reales:

```mermaid
graph TD
    subgraph Solution [Solución Api.slnx]
        ApiAppHost[Api.AppHost - Orquestación App Principal]
        ApiProject[Api - Web API Principal]
        ApiTestsAppHost[Api.Tests.AppHost - Orquestación para Tests]
        subgraph ApiTests [Api.Tests - Pruebas de Integración]
            Setup[Setup - Configuración e Inicializadores]
            Factories[Factories - Generadores de Datos Fake Bogus]
            FeaturesTests[Features - Pruebas Reales de Slices]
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

## 🧪 Estrategia de Pruebas de Integración (`Api.Tests`)

El proyecto `Api.Tests` utiliza **NUnit**, **Aspire.Hosting.Testing** para base de datos real, y **Shouldly** para aserciones legibles.

### Características del Diseño:
1. **Separación de Concernientes**: El código de arranque y base de datos reside en la carpeta `Setup/`. Las pruebas reales no contienen código de infraestructura de testing.
2. **Shouldly**: Reemplaza las aserciones tradicionales de NUnit (`Assert.That`) por métodos de extensión fluidos y legibles (ej. `user.ShouldNotBeNull()`, `user.FirstName.ShouldBe(command.FirstName)`).
3. **Fábricas de Datos Aisladas con Bogus**: La generación de comandos y modelos falsos está encapsulada dentro de la carpeta `Factories/`, evitando contaminación de datos manuales y acoplamiento en el código del test.
4. **Limpieza Absoluta (Recrearse Siempre)**: Antes de cada test, se ejecuta `EnsureDeletedAsync()` y `EnsureCreatedAsync()`.

---

## 📝 Código de Ejemplo (Prueba y Fábrica)

### Fábrica de Datos Fake (`UserFactory.cs`)
Ubicación: [UserFactory.cs](file:///C:/Users/denym/Desktop/Tests/Api.Tests/Factories/UserFactory.cs)

```csharp
public static class UserFactory
{
    public static CreateUser.Command CreateFakeCommand(string? email = null)
    {
        var faker = new Faker();
        return new CreateUser.Command(
            faker.Name.FirstName(),
            faker.Name.LastName(),
            email ?? faker.Internet.Email()
        );
    }
}
```

### Clase de Prueba Real (`UsersTests.cs`)
Ubicación: [UsersTests.cs](file:///C:/Users/denym/Desktop/Tests/Api.Tests/Features/Users/UsersTests.cs)

```csharp
[TestFixture]
public class UsersTests : FeatureTestBase
{
    [Test]
    public async Task CreateUser_ShouldCreateUserInDatabase_WhenRequestIsValid()
    {
        // Arrange - Generación aislada usando factory con Bogus
        var command = UserFactory.CreateFakeCommand();

        // Act - Simulación a través del pipeline de MediatR
        var userId = await Sender.Send(command);

        // Assert - Aserciones fluidas con Shouldly
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await context.Users.FindAsync(userId);

        user.ShouldNotBeNull();
        user.FirstName.ShouldBe(command.FirstName);
        user.LastName.ShouldBe(command.LastName);
        user.Email.Value.ShouldBe(command.Email);
    }
}
```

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
