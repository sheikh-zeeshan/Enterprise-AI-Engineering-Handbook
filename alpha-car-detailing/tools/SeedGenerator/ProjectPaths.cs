namespace SeedGenerator;

internal sealed record ProjectPaths(string Root)
{
    public string DatabaseFile => Path.Combine(Root, "src", "App_Data", "alphadb.mdf");
    public string LogDirectory => Path.Combine(Root, "logs");

    public static ProjectPaths Discover()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "AlphaCarDetailing.slnx")))
            folder = folder.Parent;
        if (folder == null) throw new InvalidOperationException("Run the utility inside the Alpha solution.");
        return new ProjectPaths(folder.FullName);
    }
}
