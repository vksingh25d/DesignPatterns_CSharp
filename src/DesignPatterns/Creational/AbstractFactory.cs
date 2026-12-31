using DesignPatterns.Abstractions;

namespace DesignPatterns.Creational;

public interface IButton
{
    string Render(string label);
}

public interface ICheckbox
{
    string Render(string label, bool isChecked);
}

/// <summary>Creates a family of related UI controls that are guaranteed to match.</summary>
public interface IUiFactory
{
    string Theme { get; }

    IButton CreateButton();

    ICheckbox CreateCheckbox();
}

public sealed class LightButton : IButton
{
    public string Render(string label) => $"[ {label} ] (light)";
}

public sealed class LightCheckbox : ICheckbox
{
    public string Render(string label, bool isChecked) => $"({(isChecked ? "x" : " ")}) {label} (light)";
}

public sealed class DarkButton : IButton
{
    public string Render(string label) => $"[[ {label} ]] (dark)";
}

public sealed class DarkCheckbox : ICheckbox
{
    public string Render(string label, bool isChecked) => $"<{(isChecked ? "#" : " ")}> {label} (dark)";
}

public sealed class LightUiFactory : IUiFactory
{
    public string Theme => "Light";

    public IButton CreateButton() => new LightButton();

    public ICheckbox CreateCheckbox() => new LightCheckbox();
}

public sealed class DarkUiFactory : IUiFactory
{
    public string Theme => "Dark";

    public IButton CreateButton() => new DarkButton();

    public ICheckbox CreateCheckbox() => new DarkCheckbox();
}

/// <summary>Client code depends only on the abstract factory and abstract products.</summary>
public sealed class SettingsDialog(IUiFactory factory)
{
    public IReadOnlyList<string> Render() =>
    [
        factory.CreateCheckbox().Render("Enable notifications", isChecked: true),
        factory.CreateButton().Render("Save"),
    ];
}

public sealed class AbstractFactoryDemo : IPatternDemo
{
    public string Name => "Abstract Factory";

    public PatternCategory Category => PatternCategory.Creational;

    public bool IsGangOfFour => true;

    public string Intent => "Provide an interface for creating families of related objects without specifying their concrete classes.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        foreach (IUiFactory factory in new IUiFactory[] { new LightUiFactory(), new DarkUiFactory() })
        {
            output.WriteLine($"{factory.Theme} theme:");
            foreach (var line in new SettingsDialog(factory).Render())
            {
                output.WriteLine($"  {line}");
            }
        }

        return Task.CompletedTask;
    }
}
