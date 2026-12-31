using System.Globalization;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Architectural.AntiCorruptionLayer;

/// <summary>The legacy system's model, with its own naming and encoding conventions.</summary>
public sealed record LegacyCustomerRecord(string CUST_NO, string CUST_NM, string STAT_CD, string OPEN_DT, string TIER_CD);

public sealed class LegacyCrmClient
{
    private readonly Dictionary<string, LegacyCustomerRecord> _records = new()
    {
        ["000042"] = new("000042", "DOE, JANE", "A", "20190315", "G"),
        ["000043"] = new("000043", "SMITH, JOHN", "I", "20101101", "S"),
    };

    public LegacyCustomerRecord? FetchCustomer(string custNo) => _records.GetValueOrDefault(custNo);
}

public enum LoyaltyTier
{
    Standard,
    Silver,
    Gold,
}

/// <summary>Our bounded context's clean domain model.</summary>
public sealed record Customer(int Id, string FullName, bool IsActive, DateOnly CustomerSince, LoyaltyTier Tier);

public interface ICustomerDirectory
{
    Customer? Find(int customerId);
}

/// <summary>Translator: the only place that knows both models.</summary>
public static class LegacyCustomerTranslator
{
    public static Customer ToDomain(LegacyCustomerRecord record)
    {
        var nameParts = record.CUST_NM.Split(',', StringSplitOptions.TrimEntries);
        var fullName = nameParts.Length == 2 ? $"{Title(nameParts[1])} {Title(nameParts[0])}" : Title(record.CUST_NM);

        return new Customer(
            int.Parse(record.CUST_NO, CultureInfo.InvariantCulture),
            fullName,
            record.STAT_CD == "A",
            DateOnly.ParseExact(record.OPEN_DT, "yyyyMMdd", CultureInfo.InvariantCulture),
            record.TIER_CD switch
            {
                "G" => LoyaltyTier.Gold,
                "S" => LoyaltyTier.Silver,
                _ => LoyaltyTier.Standard,
            });
    }

    private static string Title(string value) => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.ToLowerInvariant());
}

/// <summary>Anti-corruption layer facade: implements our interface on top of the legacy client.</summary>
public sealed class LegacyCustomerDirectory(LegacyCrmClient client) : ICustomerDirectory
{
    public Customer? Find(int customerId)
    {
        var record = client.FetchCustomer(customerId.ToString("D6", CultureInfo.InvariantCulture));
        return record is null ? null : LegacyCustomerTranslator.ToDomain(record);
    }
}

public sealed class AntiCorruptionLayerDemo : IPatternDemo
{
    public string Name => "Anti-Corruption Layer";

    public PatternCategory Category => PatternCategory.Architectural;

    public bool IsGangOfFour => false;

    public string Intent => "Isolate a domain model from a legacy or external system by translating between their models.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        var client = new LegacyCrmClient();
        ICustomerDirectory directory = new LegacyCustomerDirectory(client);

        output.WriteLine($"Legacy record: {client.FetchCustomer("000042")}");
        output.WriteLine($"Domain model:  {directory.Find(42)}");
        output.WriteLine($"Domain model:  {directory.Find(43)}");
        return Task.CompletedTask;
    }
}
