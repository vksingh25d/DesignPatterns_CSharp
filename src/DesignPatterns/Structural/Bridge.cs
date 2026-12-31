using DesignPatterns.Abstractions;

namespace DesignPatterns.Structural;

/// <summary>Implementor: how something is drawn.</summary>
public interface IRenderer
{
    string RenderCircle(double radius);

    string RenderRectangle(double width, double height);
}

public sealed class VectorRenderer : IRenderer
{
    public string RenderCircle(double radius) => $"<circle r=\"{radius}\" />";

    public string RenderRectangle(double width, double height) => $"<rect width=\"{width}\" height=\"{height}\" />";
}

public sealed class AsciiRenderer : IRenderer
{
    public string RenderCircle(double radius) => $"( circle r={radius} )";

    public string RenderRectangle(double width, double height) => $"[ rect {width}x{height} ]";
}

/// <summary>Abstraction: what is drawn. It holds a reference to the implementor (the bridge).</summary>
public abstract class Shape(IRenderer renderer)
{
    protected IRenderer Renderer { get; } = renderer;

    public abstract string Draw();

    public abstract void Resize(double factor);
}

public sealed class CircleShape(IRenderer renderer, double radius) : Shape(renderer)
{
    private double _radius = radius;

    public override string Draw() => Renderer.RenderCircle(_radius);

    public override void Resize(double factor) => _radius *= factor;
}

public sealed class RectangleShape(IRenderer renderer, double width, double height) : Shape(renderer)
{
    private double _width = width;
    private double _height = height;

    public override string Draw() => Renderer.RenderRectangle(_width, _height);

    public override void Resize(double factor)
    {
        _width *= factor;
        _height *= factor;
    }
}

public sealed class BridgeDemo : IPatternDemo
{
    public string Name => "Bridge";

    public PatternCategory Category => PatternCategory.Structural;

    public bool IsGangOfFour => true;

    public string Intent => "Decouple an abstraction from its implementation so that the two can vary independently.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        foreach (IRenderer renderer in new IRenderer[] { new VectorRenderer(), new AsciiRenderer() })
        {
            Shape[] shapes = [new CircleShape(renderer, 5), new RectangleShape(renderer, 3, 4)];
            foreach (var shape in shapes)
            {
                shape.Resize(2);
                output.WriteLine($"{renderer.GetType().Name,-15} {shape.Draw()}");
            }
        }

        output.WriteLine("2 shapes x 2 renderers = 4 combinations from 4 classes, not 4 subclasses per new renderer.");
        return Task.CompletedTask;
    }
}
