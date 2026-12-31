using System.Globalization;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

/// <summary>Visitor: one method per element type, so new operations need no changes to the elements.</summary>
public interface IShapeVisitor<out TResult>
{
    TResult VisitCircle(Circle circle);

    TResult VisitRectangle(Rectangle rectangle);

    TResult VisitTriangle(Triangle triangle);
}

public interface IVisitableShape
{
    TResult Accept<TResult>(IShapeVisitor<TResult> visitor);
}

public sealed record Circle(double Radius) : IVisitableShape
{
    public TResult Accept<TResult>(IShapeVisitor<TResult> visitor) => visitor.VisitCircle(this);
}

public sealed record Rectangle(double Width, double Height) : IVisitableShape
{
    public TResult Accept<TResult>(IShapeVisitor<TResult> visitor) => visitor.VisitRectangle(this);
}

public sealed record Triangle(double A, double B, double C) : IVisitableShape
{
    public TResult Accept<TResult>(IShapeVisitor<TResult> visitor) => visitor.VisitTriangle(this);
}

public sealed class AreaVisitor : IShapeVisitor<double>
{
    public double VisitCircle(Circle circle) => Math.PI * circle.Radius * circle.Radius;

    public double VisitRectangle(Rectangle rectangle) => rectangle.Width * rectangle.Height;

    public double VisitTriangle(Triangle triangle)
    {
        var s = (triangle.A + triangle.B + triangle.C) / 2;
        return Math.Sqrt(s * (s - triangle.A) * (s - triangle.B) * (s - triangle.C));
    }
}

public sealed class JsonExportVisitor : IShapeVisitor<string>
{
    public string VisitCircle(Circle circle) => Format($"{{\"type\":\"circle\",\"r\":{circle.Radius}}}");

    public string VisitRectangle(Rectangle rectangle) => Format($"{{\"type\":\"rect\",\"w\":{rectangle.Width},\"h\":{rectangle.Height}}}");

    public string VisitTriangle(Triangle triangle) => Format($"{{\"type\":\"triangle\",\"sides\":[{triangle.A},{triangle.B},{triangle.C}]}}");

    private static string Format(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);
}

public sealed class VisitorDemo : IPatternDemo
{
    public string Name => "Visitor";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Represent an operation to be performed on the elements of an object structure without changing their classes.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        IVisitableShape[] shapes = [new Circle(1), new Rectangle(3, 4), new Triangle(3, 4, 5)];
        var area = new AreaVisitor();
        var json = new JsonExportVisitor();

        foreach (var shape in shapes)
        {
            output.WriteLine($"{shape.Accept(json),-45} area={shape.Accept(area):0.00}");
        }

        output.WriteLine($"Total area: {shapes.Sum(s => s.Accept(area)):0.00}");
        return Task.CompletedTask;
    }
}
