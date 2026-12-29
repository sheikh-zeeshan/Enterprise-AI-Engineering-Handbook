using System.Text.Json;
using System.Text.Json.Nodes;

string[] states = ["To do", "In progress", "Blocked", "Done"];
const string usage = "ProjectTracker [--board path] list | show P1-05 | set-status P1-05 --status Done --evidence reference";
try
{
    string path;
    if (args is ["--board", var file, ..])
    {
        path = Path.GetFullPath(file);
        args = args[2..];
    }
    else
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "planning", "task-board.json")))
            folder = folder.Parent;
        if (folder == null) throw new ArgumentException("Specify --board path before the command.");
        path = Path.Combine(folder.FullName, "planning", "task-board.json");
    }

    using var lease = new FileStream(path + ".lock", FileMode.CreateNew, FileAccess.Write,
        FileShare.None, 1, FileOptions.DeleteOnClose);
    var original = File.ReadAllBytes(path);
    var board = JsonNode.Parse(original)?.AsArray() ?? throw new InvalidDataException("Expected an array.");
    var tasks = board.OfType<JsonObject>().Where(row => (int?)row["type"] == 1)
        .ToDictionary(row => ((string)row["name"]!).Split(' ')[0], StringComparer.OrdinalIgnoreCase);
    if (args is ["list"])
    {
        foreach (var task in tasks.Values)
            Console.WriteLine($"{states[(int)task["status"]!],-12} {task["name"]}");
        return 0;
    }

    if (args.Length < 2 || !tasks.TryGetValue(args[1], out var selected))
        throw new ArgumentException(usage);
    if (args is ["show", _])
    {
        Console.WriteLine(selected.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }

    if (args is not ["set-status", _, "--status", var state, "--evidence", var evidence]
        || string.IsNullOrWhiteSpace(evidence))
        throw new ArgumentException(usage);
    var status = Array.FindIndex(states, value => value.Equals(state, StringComparison.OrdinalIgnoreCase));
    if (status < 0) throw new ArgumentException(string.Join(", ", states));
    selected["status"] = status;
    var notes = (string?)selected["notes"];
    selected["notes"] = string.IsNullOrWhiteSpace(notes) ? evidence : notes + "\n" + evidence;
    var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
    try
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All)
        };
        File.WriteAllText(temporary, board.ToJsonString(options) + "\n");
        if (!File.ReadAllBytes(path).SequenceEqual(original))
            throw new IOException("Board changed during update.");
        File.Replace(temporary, path, null);
        Console.WriteLine($"{args[1]} {states[status]}");
    }
    finally
    {
        File.Delete(temporary);
    }
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
