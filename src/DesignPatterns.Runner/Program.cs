using DesignPatterns.Abstractions;

return await RunAsync(args);

static async Task<int> RunAsync(string[] args)
{
    var command = args.Length > 0 ? args[0].ToLowerInvariant() : "list";

    switch (command)
    {
        case "list":
            PrintCatalog();
            return 0;

        case "run" when args.Length > 1 && args[1].Equals("all", StringComparison.OrdinalIgnoreCase):
            foreach (var demo in PatternCatalog.All)
            {
                await RunDemoAsync(demo);
            }

            return 0;

        case "run" when args.Length > 1:
            var name = string.Join(' ', args.Skip(1));
            var match = PatternCatalog.Find(name);
            if (match is null)
            {
                Console.Error.WriteLine($"Unknown pattern '{name}'. Run 'list' to see available patterns.");
                return 1;
            }

            await RunDemoAsync(match);
            return 0;

        default:
            PrintUsage();
            return command is "help" or "--help" or "-h" ? 0 : 1;
    }
}

static void PrintCatalog()
{
    foreach (var group in PatternCatalog.All.GroupBy(d => d.Category))
    {
        Console.WriteLine($"{group.Key} ({group.Count()})");
        foreach (var demo in group)
        {
            var gof = demo.IsGangOfFour ? "GoF" : "   ";
            Console.WriteLine($"  [{gof}] {demo.Name,-28} {demo.Intent}");
        }

        Console.WriteLine();
    }

    Console.WriteLine($"{PatternCatalog.All.Count} patterns. Run one with: design-patterns run \"<name>\"");
}

static async Task RunDemoAsync(IPatternDemo demo)
{
    Console.WriteLine(new string('=', 72));
    Console.WriteLine($"{demo.Name} ({demo.Category}{(demo.IsGangOfFour ? ", GoF" : string.Empty)})");
    Console.WriteLine(demo.Intent);
    Console.WriteLine(new string('-', 72));
    await demo.RunAsync(Console.Out);
    Console.WriteLine();
}

static void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  design-patterns list               List every pattern in the catalog");
    Console.WriteLine("  design-patterns run <name>         Run one pattern demo, e.g. run \"Circuit Breaker\"");
    Console.WriteLine("  design-patterns run all            Run every demo");
}
