using System.Globalization;
using Serilog;
using Spectre.Console;

namespace SeedGenerator;

internal sealed class Application(DataGenerator generator, SeedScript script, SeedDatabase database,
    DatabaseBrowser browser, ProjectPaths paths, ILogger logger)
{
    public async Task<int> RunAsync(string[] args)
    {
        try
        {
            string command = args.FirstOrDefault()?.ToLowerInvariant() ?? "menu";
            if (command is "help" or "--help")
            {
                Console.WriteLine("SeedGenerator [menu|preview|apply|export-sql|browse] [--count 2] [--start 1] [--date yyyy-MM-dd] [--seed 101] [--output file.sql]");
                Console.WriteLine("--count selects customer/vehicle pairs. --start sets the first customer number. Matching rows are skipped.");
                Console.WriteLine("Use ALPHA_SQL_CONNECTION for an attached database. Default: LocalDB. Apply checks the exact MDF path.");
                return 0;
            }
            if (command == "menu" && Console.IsInputRedirected) command = "preview";
            var date = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5)).AddDays(1);
            var seed = int.Parse(Environment.GetEnvironmentVariable("ALPHA_SEED") ?? "101");
            int count = 2;
            int startNumber = 1;
            string? output = null;
            for (int i = 1; i < args.Length; i += 2)
            {
                if (i + 1 >= args.Length) throw new ArgumentException("Missing option value.");
                switch (args[i])
                {
                    case "--count": count = int.Parse(args[i + 1]); break;
                    case "--start": startNumber = int.Parse(args[i + 1]); break;
                    case "--date": date = DateOnly.ParseExact(args[i + 1], "yyyy-MM-dd", CultureInfo.InvariantCulture); break;
                    case "--seed": seed = int.Parse(args[i + 1]); break;
                    case "--output": output = Path.GetFullPath(args[i + 1]); break;
                    default: throw new ArgumentException("Unknown option. Use --help.");
                }
            }
            if (date.Year < 2020) throw new ArgumentException("Choose a service date from 2020 onward.");

            do
            {
                Console.WriteLine($"Alpha Central | {date:yyyy-MM-dd} 08:00-09:00 UTC | Seed {seed} | PKR 800 / 30 minutes");
                var action = command == "menu"
                    ? AnsiConsole.Prompt(new SelectionPrompt<string>().Title("SeedGenerator").AddChoices("preview", "export-sql", "apply", "browse", "exit"))
                    : command;
                if (action == "exit") return 0;
                if (action == "browse")
                {
                    logger.Information("Browsing reference data");
                    Console.WriteLine(paths.DatabaseFile);
                    await browser.BrowseAsync();
                    continue;
                }
                if (command == "menu")
                {
                    count = AskPositive("Customer and vehicle pairs", count);
                    startNumber = AskPositive("First customer number", startNumber);
                }
                var plan = generator.Generate(date, seed, count, startNumber);
                logger.Information("{Action} for {ServiceDate} with seed {Seed}, count {Count}, start {Start}",
                    action, date, seed, count, startNumber);
                ShowOrder(plan, startNumber, count);
                switch (action)
                {
                    case "preview":
                        Preview(plan);
                        break;
                    case "export-sql":
                        var path = await script.ExportAsync(plan, date, output);
                        Console.WriteLine($"SQL exported to {path}");
                        logger.Information("Exported {Path}", path);
                        break;
                    case "apply":
                        Console.WriteLine(paths.DatabaseFile);
                        if (command == "menu" && !AnsiConsole.Confirm("Apply the reference fixtures?", false)) break;
                        var inserted = await database.ApplyAsync(script.Build(plan));
                        Console.WriteLine($"Committed {inserted} new rows out of {plan.Rows.Count} fixtures.");
                        logger.Information("Committed {Inserted} reference rows", inserted);
                        break;
                    default: throw new ArgumentException("Unknown command. Use --help.");
                }
            } while (command == "menu");
            return 0;
        }
        catch (Exception ex)
        {
            logger.Error("SeedGenerator failed: {Type} ({Code})", ex.GetType().Name, ex.HResult);
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static int AskPositive(string label, int defaultValue) =>
        AnsiConsole.Prompt(new TextPrompt<int>(label)
            .DefaultValue(defaultValue)
            .Validate(value => value > 0 ? ValidationResult.Success() : ValidationResult.Error("Enter a positive number.")));

    private static void ShowOrder(Fixtures plan, int start, int count)
    {
        Console.WriteLine($"Customers {start} through {start + (count - 1)}. Existing matching rows are skipped.");
        var counts = new Table().AddColumns("Order", "Reference table", "Planned rows");
        int step = 0;
        foreach (var group in plan.InsertionOrder)
            counts.AddRow((++step).ToString(), group.Key, group.Count().ToString());
        AnsiConsole.Write(counts);
        Console.WriteLine($"{plan.Rows.Count} reference rows planned. No existing rows are deleted or updated.");
    }

    private static void Preview(Fixtures plan)
    {
        foreach (var group in plan.InsertionOrder)
        {
            foreach (var row in group.Where(r => r.Columns[0] == "Id").Take(5))
                Console.WriteLine($"{row.Table}: {string.Join(" | ", row.Values)}");
        }
    }
}
