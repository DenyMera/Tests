using Api.Application.Features.Users;
using Api.Tests.Setup;
using Api.Tests.Factories;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using Shouldly;
using System.Collections.Concurrent;

namespace Api.Tests.Infrastructure;

[TestFixture]
public class BehaviorsTests : FeatureTestBase
{
    private class LogEntry
    {
        public LogLevel LogLevel { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    private class TestLogger<T> : ILogger<T>
    {
        private readonly ConcurrentBag<LogEntry> _logs;

        public TestLogger(ConcurrentBag<LogEntry> logs)
        {
            _logs = logs;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, 
            EventId eventId, 
            TState state, 
            Exception? exception, 
            Func<TState, Exception?, string> formatter)
        {
            _logs.Add(new LogEntry
            {
                LogLevel = logLevel,
                Message = formatter(state, exception)
            });
        }
    }

    private class TestLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentBag<LogEntry> _logs;

        public TestLoggerProvider(ConcurrentBag<LogEntry> logs)
        {
            _logs = logs;
        }

        public ILogger CreateLogger(string categoryName)
        {
            // Return typed logger or wrap it
            return new TestLogger<object>(_logs);
        }

        public void Dispose() { }
    }

    [Test]
    public async Task LoggingBehavior_ShouldWriteStartAndEndLogs_WhenRequestSucceeds()
    {
        // Arrange
        var logs = new ConcurrentBag<LogEntry>();
        
        // Spin up a factory with custom logging provider
        using var customFactory = Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(new TestLoggerProvider(logs));
            });
        });

        using var scope = customFactory.Services.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var command = UserFactory.CreateFakeCommand();

        // Act
        await sender.Send(command);

        // Assert
        var logMessages = logs.Select(l => l.Message).ToList();
        
        logMessages.Any(m => m.Contains("Iniciando procesamiento de solicitud MediatR") && m.Contains(typeof(CreateUser.Command).FullName!))
            .ShouldBeTrue();

        logMessages.Any(m => m.Contains("Procesamiento de solicitud MediatR completado con éxito") && m.Contains(typeof(CreateUser.Command).FullName!))
            .ShouldBeTrue();
    }

    [Test]
    public async Task PerformanceBehavior_ShouldNotLogWarning_WhenRequestIsFast()
    {
        // Arrange
        var logs = new ConcurrentBag<LogEntry>();
        using var customFactory = Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(new TestLoggerProvider(logs));
            });
        });

        using var scope = customFactory.Services.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var command = UserFactory.CreateFakeCommand();

        // Act
        await sender.Send(command);

        // Assert
        var warningLogs = logs.Where(l => l.LogLevel == LogLevel.Warning).ToList();
        warningLogs.Any(l => l.Message.Contains("Ejecución lenta detectada")).ShouldBeFalse();
    }
}
