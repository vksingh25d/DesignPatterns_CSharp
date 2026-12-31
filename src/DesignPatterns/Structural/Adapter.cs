using System.Globalization;
using System.Xml.Linq;
using DesignPatterns.Abstractions;

namespace DesignPatterns.Structural;

public sealed record PaymentResult(bool Succeeded, string TransactionId);

/// <summary>Target interface the application expects.</summary>
public interface IPaymentProcessor
{
    PaymentResult Pay(decimal amount, string currency);
}

/// <summary>Adaptee: an existing gateway with an incompatible, XML-based API.</summary>
public sealed class LegacyXmlPaymentGateway
{
    public string Submit(string xmlRequest)
    {
        var request = XElement.Parse(xmlRequest);
        var cents = (long)request.Element("AmountInCents")!;
        var status = cents > 0 ? "APPROVED" : "DECLINED";
        return new XElement("Response", new XElement("Status", status), new XElement("Ref", $"LGC-{cents}")).ToString();
    }
}

/// <summary>Adapter: implements the target interface by translating calls to the adaptee.</summary>
public sealed class LegacyPaymentAdapter(LegacyXmlPaymentGateway gateway) : IPaymentProcessor
{
    public PaymentResult Pay(decimal amount, string currency)
    {
        var request = new XElement(
            "Request",
            new XElement("AmountInCents", ((long)(amount * 100)).ToString(CultureInfo.InvariantCulture)),
            new XElement("Currency", currency.ToUpperInvariant()));

        var response = XElement.Parse(gateway.Submit(request.ToString()));
        return new PaymentResult((string?)response.Element("Status") == "APPROVED", (string)response.Element("Ref")!);
    }
}

public sealed class AdapterDemo : IPatternDemo
{
    public string Name => "Adapter";

    public PatternCategory Category => PatternCategory.Structural;

    public bool IsGangOfFour => true;

    public string Intent => "Convert the interface of a class into another interface clients expect.";

    public Task RunAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        IPaymentProcessor processor = new LegacyPaymentAdapter(new LegacyXmlPaymentGateway());
        var result = processor.Pay(49.99m, "usd");
        output.WriteLine($"Client called IPaymentProcessor.Pay(49.99, USD) -> succeeded={result.Succeeded}, txn={result.TransactionId}");
        output.WriteLine("The adapter translated decimal dollars into the legacy gateway's XML cents format and back.");
        return Task.CompletedTask;
    }
}
