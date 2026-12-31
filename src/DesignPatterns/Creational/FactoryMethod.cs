using DesignPatterns.Abstractions;

namespace DesignPatterns.Creational;

public interface INotification
{
    string Channel { get; }

    string Send(string recipient, string message);
}

public sealed class EmailNotification : INotification
{
    public string Channel => "Email";

    public string Send(string recipient, string message) => $"Email to {recipient}: {message}";
}

public sealed class SmsNotification : INotification
{
    public string Channel => "SMS";

    public string Send(string recipient, string message) => $"SMS to {recipient}: {message[..Math.Min(message.Length, 160)]}";
}

public sealed class PushNotification : INotification
{
    public string Channel => "Push";

    public string Send(string recipient, string message) => $"Push to device of {recipient}: {message}";
}

/// <summary>
/// Creator. The shared workflow lives here; subclasses decide which product to instantiate.
/// </summary>
public abstract class NotificationService
{
    public string Notify(string recipient, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        var notification = CreateNotification();
        return notification.Send(recipient, message);
    }

    protected abstract INotification CreateNotification();
}

public sealed class EmailNotificationService : NotificationService
{
    protected override INotification CreateNotification() => new EmailNotification();
}

public sealed class SmsNotificationService : NotificationService
{
    protected override INotification CreateNotification() => new SmsNotification();
}

public sealed class PushNotificationService : NotificationService
{
    protected override INotification CreateNotification() => new PushNotification();
}

public sealed class FactoryMethodDemo : IPatternDemo
{
    public string Name => "Factory Method";

    public PatternCategory Category => PatternCategory.Creational;

    public bool IsGangOfFour => true;

    public string Intent => "Define an interface for creating an object, but let subclasses decide which class to instantiate.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        NotificationService[] services = [new EmailNotificationService(), new SmsNotificationService(), new PushNotificationService()];
        foreach (var service in services)
        {
            output.WriteLine(service.Notify("alice", "Your order has shipped"));
        }

        return Task.CompletedTask;
    }
}
