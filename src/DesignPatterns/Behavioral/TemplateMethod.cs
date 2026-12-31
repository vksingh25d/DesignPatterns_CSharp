using System.Globalization;
using System.Text;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Behavioral;

public sealed record SalesRecord(string Region, decimal Amount);

/// <summary>
/// Template method <see cref="Export"/> fixes the algorithm's skeleton; subclasses fill in the steps.
/// </summary>
public abstract class ReportExporter
{
    public string Export(IEnumerable<SalesRecord> records)
    {
        var rows = Filter(records).OrderBy(r => r.Region, StringComparer.Ordinal).ToList();
        var builder = new StringBuilder();
        WriteHeader(builder);
        foreach (var row in rows)
        {
            WriteRow(builder, row);
        }

        WriteFooter(builder, rows.Sum(r => r.Amount));
        return builder.ToString().TrimEnd();
    }

    /// <summary>Hook with a default implementation that subclasses may override.</summary>
    protected virtual IEnumerable<SalesRecord> Filter(IEnumerable<SalesRecord> records) => records;

    protected abstract void WriteHeader(StringBuilder builder);

    protected abstract void WriteRow(StringBuilder builder, SalesRecord record);

    protected abstract void WriteFooter(StringBuilder builder, decimal total);
}

public sealed class CsvReportExporter : ReportExporter
{
    protected override void WriteHeader(StringBuilder builder) => builder.AppendLine("region,amount");

    protected override void WriteRow(StringBuilder builder, SalesRecord record) =>
        builder.AppendLine(CultureInfo.InvariantCulture, $"{record.Region},{record.Amount:0.00}");

    protected override void WriteFooter(StringBuilder builder, decimal total) =>
        builder.AppendLine(CultureInfo.InvariantCulture, $"TOTAL,{total:0.00}");
}

public sealed class MarkdownReportExporter(decimal minimumAmount) : ReportExporter
{
    protected override IEnumerable<SalesRecord> Filter(IEnumerable<SalesRecord> records) =>
        records.Where(r => r.Amount >= minimumAmount);

    protected override void WriteHeader(StringBuilder builder) => builder.AppendLine("| Region | Amount |").AppendLine("|---|---:|");

    protected override void WriteRow(StringBuilder builder, SalesRecord record) =>
        builder.AppendLine(CultureInfo.InvariantCulture, $"| {record.Region} | {record.Amount:0.00} |");

    protected override void WriteFooter(StringBuilder builder, decimal total) =>
        builder.AppendLine(CultureInfo.InvariantCulture, $"| **Total** | **{total:0.00}** |");
}

public sealed class TemplateMethodDemo : IPatternDemo
{
    public string Name => "Template Method";

    public PatternCategory Category => PatternCategory.Behavioral;

    public bool IsGangOfFour => true;

    public string Intent => "Define the skeleton of an algorithm, deferring some steps to subclasses.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        SalesRecord[] sales = [new("EMEA", 1200m), new("APAC", 300m), new("AMER", 2500m)];
        output.WriteLine(new CsvReportExporter().Export(sales));
        output.WriteLine();
        output.WriteLine(new MarkdownReportExporter(minimumAmount: 1000m).Export(sales));
        return Task.CompletedTask;
    }
}
