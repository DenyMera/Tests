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

A continuación se muestra la organización completa de la solución, incluyendo los comportamientos de pipeline (Behaviors) y su correspondiente suite de tests:

```mermaid
graph TD
    subgraph Solution [Solución Api.slnx]
        ApiAppHost[Api.AppHost - Orquestación App Principal]
        subgraph ApiProject [Api - Web API Principal]
            Domain[Domain - Entidades y Value Objects]
            Application[Application - Slices Verticales CQRS]
            subgraph Infrastructure [Infrastructure - Persistencia y Transversales]
                Behaviors[Behaviors - LoggingBehavior & PerformanceBehavior]
                DI[DependencyInjection.cs - Registro DI]
            end
        end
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
            subgraph InfrastructureTests [Infrastructure - Pruebas de Sistema]
                BehaviorsTests[BehaviorsTests.cs - Pruebas de Pipelines]
            end
        end
    end

    ApiTests --> ApiProject
    ApiTests --> ApiTestsAppHost
```

---

## ⚙️ Comportamientos de Pipeline (MediatR Behaviors)

Los comportamientos (pipeline behaviors) interceptan cada solicitud enviada por el pipeline de MediatR de manera transversal:

1. **`LoggingBehavior`:** Intercepta la solicitud para registrar el inicio, finalización exitosa o fallo de cada comando y consulta, imprimiendo el nombre calificado del tipo de request.
2. **`PerformanceBehavior`:** Monitorea la ejecución mediante un `Stopwatch`. Si la ejecución supera un umbral límite de **500 ms**, emite una advertencia (`LogWarning`) detallando el retraso para facilitar auditorías de rendimiento.
3. **Registro Automático (DI):** Registrados como open behaviors en [DependencyInjection.cs](file:///C:/Users/denym/Desktop/Tests/Api/Infrastructure/DependencyInjection.cs):
   ```csharp
   services.AddMediatR(cfg => {
       cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
       cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
       cfg.AddOpenBehavior(typeof(PerformanceBehavior<,>));
   });
   ```

---

## ⚡ Optimización del Rendimiento en Pruebas de Integración

Para maximizar la velocidad y evitar bloqueos transitorios en el contenedor de base de datos SQL Server, implementamos las siguientes optimizaciones:
1. **Instancia de Servidor Compartida:** El `WebApplicationFactory` se levanta una única vez en [TestInitializer.cs](file:///C:/Users/denym/Desktop/Tests/Api.Tests/Setup/TestInitializer.cs), compartiendo el host ASP.NET Core entre todas las ejecuciones.
2. **Liberación de Pool de Conexiones:** En `FeatureTestBase.cs`, llamamos a `SqlConnection.ClearAllPools()` antes de recrear el esquema de base de datos para impedir que conexiones inactivas impidan el bloqueo exclusivo necesario en SQL Server.
3. **Ejecución Secuencial:** El atributo `[assembly: NonParallelizable]` desactiva ejecuciones en paralelo para evitar condiciones de carrera por el uso de la misma base de datos física.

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
