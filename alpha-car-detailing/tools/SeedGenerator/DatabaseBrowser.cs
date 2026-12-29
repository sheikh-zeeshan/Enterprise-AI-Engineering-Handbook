using Spectre.Console;

namespace SeedGenerator;

internal sealed class DatabaseBrowser(SeedDatabase database)
{
    private const int PageSize = 10;

    public async Task BrowseAsync()
    {
        var tables = (await database.GetTablesAsync()).ToDictionary(t => t.Name);
        while (true)
        {
            var name = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Table").PageSize(12)
                .UseConverter(Markup.Escape).AddChoices(tables.Keys.Append("Back")));
            if (name == "Back") return;

            var selected = tables[name];
            var total = await database.CountAsync(selected);
            long offset = 0;
            while (true)
            {
                Console.WriteLine($"{name} | {total} rows | Page {offset / PageSize + 1}");
                foreach (var row in await database.ReadPageAsync(selected, offset, PageSize))
                {
                    var table = new Table().AddColumns("Column", "Value");
                    foreach (var (column, item) in row)
                    {
                        var value = item switch
                        {
                            DBNull => "NULL",
                            byte[] bytes => Convert.ToHexString(bytes),
                            DateTime time => time.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                            _ => item.ToString() ?? ""
                        };
                        table.AddRow(Markup.Escape(column), Markup.Escape(value));
                    }
                    AnsiConsole.Write(table);
                }

                var actions = new List<string>();
                if (offset + PageSize < total) actions.Add("Next");
                if (offset > 0) actions.Add("Previous");
                actions.Add("Tables");
                var choice = AnsiConsole.Prompt(new SelectionPrompt<string>().AddChoices(actions));
                if (choice == "Tables") break;
                offset += choice == "Next" ? PageSize : -PageSize;
            }
        }
    }
}
