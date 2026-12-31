using System.Reflection;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.DependencyInjection;

public enum Lifetime
{
    Transient,
    Singleton,
}

/// <summary>
/// Minimal inversion-of-control container that performs constructor injection, so the mechanics behind
/// Microsoft.Extensions.DependencyInjection are visible. Production code should use that library.
/// </summary>
public sealed class ServiceContainer
{
    private readonly Dictionary<Type, (Type Implementation, Lifetime Lifetime)> _registrations = [];
    private readonly Dictionary<Type, object> _singletons = [];

    public ServiceContainer AddTransient<TService, TImplementation>()
        where TImplementation : class, TService =>
        Register(typeof(TService), typeof(TImplementation), Lifetime.Transient);

    public ServiceContainer AddSingleton<TService, TImplementation>()
        where TImplementation : class, TService =>
        Register(typeof(TService), typeof(TImplementation), Lifetime.Singleton);

    public T Resolve<T>() => (T)Resolve(typeof(T), []);

    private ServiceContainer Register(Type service, Type implementation, Lifetime lifetime)
    {
        _registrations[service] = (implementation, lifetime);
        return this;
    }

    private object Resolve(Type service, HashSet<Type> resolving)
    {
        if (!_registrations.TryGetValue(service, out var registration))
        {
            throw new InvalidOperationException($"No registration for {service.Name}.");
        }

        if (registration.Lifetime == Lifetime.Singleton && _singletons.TryGetValue(service, out var existing))
        {
            return existing;
        }

        if (!resolving.Add(service))
        {
            throw new InvalidOperationException($"Circular dependency detected while resolving {service.Name}.");
        }

        var constructor = registration.Implementation
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .OrderByDescending(c => c.GetParameters().Length)
            .First();

        var arguments = constructor.GetParameters().Select(p => Resolve(p.ParameterType, resolving)).ToArray();
        var instance = constructor.Invoke(arguments);
        resolving.Remove(service);

        if (registration.Lifetime == Lifetime.Singleton)
        {
            _singletons[service] = instance;
        }

        return instance;
    }
}

public interface IClock
{
    DateTimeOffset Now { get; }
}

public interface IGreetingFormatter
{
    string Format(string name);
}

public interface IGreeter
{
    string Greet(string name);
}

public sealed class FixedClock : IClock
{
    public DateTimeOffset Now { get; } = new(2025, 1, 1, 9, 0, 0, TimeSpan.Zero);
}

public sealed class TimeOfDayFormatter(IClock clock) : IGreetingFormatter
{
    public string Format(string name) => $"Good {(clock.Now.Hour < 12 ? "morning" : "afternoon")}, {name}";
}

/// <summary>Depends only on abstractions; the container supplies the concrete classes.</summary>
public sealed class Greeter(IGreetingFormatter formatter) : IGreeter
{
    public string Greet(string name) => formatter.Format(name) + "!";
}

public sealed class DependencyInjectionDemo : IPatternDemo
{
    public string Name => "Dependency Injection";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Supply an object's dependencies from the outside instead of having it construct them itself.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var container = new ServiceContainer()
            .AddSingleton<IClock, FixedClock>()
            .AddTransient<IGreetingFormatter, TimeOfDayFormatter>()
            .AddTransient<IGreeter, Greeter>();

        output.WriteLine(container.Resolve<IGreeter>().Greet("Alice"));
        output.WriteLine($"Singleton IClock reused: {ReferenceEquals(container.Resolve<IClock>(), container.Resolve<IClock>())}");
        output.WriteLine($"Transient IGreeter reused: {ReferenceEquals(container.Resolve<IGreeter>(), container.Resolve<IGreeter>())}");
        return Task.CompletedTask;
    }
}
