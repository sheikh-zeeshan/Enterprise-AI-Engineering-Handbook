namespace SeedGenerator;

internal sealed record FixtureRow(string Table, string[] Columns, string[] Values);

internal sealed class Fixtures
{
    private readonly List<FixtureRow> rows = [];
    public IReadOnlyList<FixtureRow> Rows => rows;

    // GroupBy preserves the first occurrence of each table in the generator's dependency order.
    public IEnumerable<IGrouping<string, FixtureRow>> InsertionOrder => rows.GroupBy(row => row.Table);

    public void Add(string table, string columns, params string[] values)
    {
        var fields = columns.Split(' ');
        if (fields.Length != values.Length) throw new InvalidOperationException(table);
        rows.Add(new FixtureRow(table, fields, values));
    }
}
