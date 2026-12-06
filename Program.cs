using System.Text;

namespace Konsole;

internal static class Program
{
    private const string Version = "1.0.0";
    private static readonly List<string> History = [];
    private static readonly Dictionary<string, Action<string[]>> Commands = new(StringComparer.OrdinalIgnoreCase);
    private static string CurrentTheme = "cyan";
    private static bool IsRunning = true;

    private static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        try
        {
            Console.Title = $"Konsole {Version}";
        }
        catch
        {
        }

        RegisterCommands();
        ShowWelcome();

        while (IsRunning)
        {
            WritePrompt();
            var input = ReadCommand();

            if (input is null)
                break;

            if (string.IsNullOrWhiteSpace(input))
                continue;

            History.Add(input);
            Execute(input);
        }

        WriteColor("\n  Konsole session ended. See you next time!\n", ConsoleColor.DarkGray);
        return 0;
    }

    private static void RegisterCommands()
    {
        Commands["help"] = _ => ShowHelp();
        Commands["clear"] = _ => Console.Clear();
        Commands["cls"] = _ => Console.Clear();
        Commands["echo"] = args => WriteLine(string.Join(' ', args));
        Commands["date"] = _ => WriteLine(DateTime.Now.ToString("D"));
        Commands["time"] = _ => WriteLine(DateTime.Now.ToString("T"));
        Commands["whoami"] = _ => WriteLine(Environment.UserName);
        Commands["hostname"] = _ => WriteLine(Environment.MachineName);
        Commands["pwd"] = _ => WriteLine(Environment.CurrentDirectory);
        Commands["history"] = _ => ShowHistory();
        Commands["about"] = _ => ShowAbout();
        Commands["version"] = _ => WriteLine($"Konsole {Version}");
        Commands["theme"] = SetTheme;
        Commands["exit"] = _ => IsRunning = false;
        Commands["quit"] = _ => IsRunning = false;
    }

    private static void ShowWelcome()
    {
        Console.Clear();
        WriteColor("  ██╗  ██╗ ██████╗ ███╗   ██╗███████╗ ██████╗ ██╗     ███████╗\n", ConsoleColor.Cyan);
        WriteColor("  ██║ ██╔╝██╔═══██╗████╗  ██║██╔════╝██╔═══██╗██║     ██╔════╝\n", ConsoleColor.Cyan);
        WriteColor("  █████╔╝ ██║   ██║██╔██╗ ██║███████╗██║   ██║██║     █████╗  \n", ConsoleColor.Cyan);
        WriteColor("  ██╔═██╗ ██║   ██║██║╚██╗██║╚════██║██║   ██║██║     ██╔══╝  \n", ConsoleColor.Cyan);
        WriteColor("  ██║  ██╗╚██████╔╝██║ ╚████║███████║╚██████╔╝███████╗███████╗\n", ConsoleColor.Cyan);
        WriteColor("  ╚═╝  ╚═╝ ╚═════╝ ╚═╝  ╚═══╝╚══════╝ ╚═════╝ ╚══════╝╚══════╝\n", ConsoleColor.Cyan);
        Console.WriteLine();
        WriteColor($"  KONSOLE", ConsoleColor.White);
        WriteColor($"  v{Version}", ConsoleColor.DarkGray);
        WriteColor("  •  Interactive command interface\n", ConsoleColor.Gray);
        Console.WriteLine();
        WriteColor("  Type ", ConsoleColor.DarkGray);
        WriteColor("help", GetAccent());
        WriteColor(" to see available commands.\n", ConsoleColor.DarkGray);
        Console.WriteLine();
    }

    private static void WritePrompt()
    {
        WriteColor("  ", ConsoleColor.DarkGray);
        WriteColor(Environment.UserName, ConsoleColor.Green);
        WriteColor("@", ConsoleColor.DarkGray);
        WriteColor("konsole", GetAccent());
        WriteColor(" ", ConsoleColor.DarkGray);
        WriteColor("› ", ConsoleColor.White);
    }

    private static string? ReadCommand()
    {
        if (Console.IsInputRedirected)
            return Console.ReadLine();

        var buffer = new StringBuilder();
        var historyIndex = History.Count;

        while (true)
        {
            var key = Console.ReadKey(true);

            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return buffer.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (buffer.Length > 0)
                {
                    buffer.Length--;
                    Console.Write("\b \b");
                }

                continue;
            }

            if (key.Key == ConsoleKey.UpArrow)
            {
                if (History.Count == 0)
                    continue;

                historyIndex = Math.Max(0, historyIndex - 1);
                ReplaceInput(buffer, History[historyIndex]);
                continue;
            }

            if (key.Key == ConsoleKey.DownArrow)
            {
                if (History.Count == 0)
                    continue;

                historyIndex = Math.Min(History.Count, historyIndex + 1);
                ReplaceInput(buffer, historyIndex == History.Count ? string.Empty : History[historyIndex]);
                continue;
            }

            if (key.Key == ConsoleKey.Tab)
            {
                CompleteInput(buffer);
                continue;
            }

            if (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control))
            {
                Console.WriteLine("^C");
                return string.Empty;
            }

            if (key.Key == ConsoleKey.D && key.Modifiers.HasFlag(ConsoleModifiers.Control) && buffer.Length == 0)
            {
                Console.WriteLine();
                return null;
            }

            if (!char.IsControl(key.KeyChar))
            {
                buffer.Append(key.KeyChar);
                Console.Write(key.KeyChar);
            }
        }
    }

    private static void ReplaceInput(StringBuilder buffer, string value)
    {
        Console.Write(new string('\b', buffer.Length));
        Console.Write(new string(' ', buffer.Length));
        Console.Write(new string('\b', buffer.Length));
        buffer.Clear();
        buffer.Append(value);
        Console.Write(value);
    }

    private static void CompleteInput(StringBuilder buffer)
    {
        var current = buffer.ToString();
        if (current.Contains(' '))
            return;

        var matches = Commands.Keys
            .Where(command => command.StartsWith(current, StringComparison.OrdinalIgnoreCase))
            .OrderBy(command => command)
            .ToArray();

        if (matches.Length == 1)
        {
            ReplaceInput(buffer, matches[0]);
            return;
        }

        if (matches.Length > 1)
        {
            Console.WriteLine();
            WriteColor("  " + string.Join("    ", matches) + "\n", ConsoleColor.DarkGray);
            WritePrompt();
            Console.Write(current);
        }
    }

    private static void Execute(string input)
    {
        string[] parts;

        try
        {
            parts = ParseArguments(input);
        }
        catch (FormatException exception)
        {
            WriteError(exception.Message);
            return;
        }

        if (parts.Length == 0)
            return;

        var command = parts[0];
        var args = parts.Skip(1).ToArray();

        if (!Commands.TryGetValue(command, out var action))
        {
            WriteError($"Command not found: {command}");
            WriteColor("  Type ", ConsoleColor.DarkGray);
            WriteColor("help", GetAccent());
            WriteColor(" to view available commands.\n", ConsoleColor.DarkGray);
            return;
        }

        try
        {
            action(args);
        }
        catch (Exception exception)
        {
            WriteError(exception.Message);
        }
    }

    private static string[] ParseArguments(string input)
    {
        var arguments = new List<string>();
        var current = new StringBuilder();
        var quote = '\0';
        var escaping = false;

        foreach (var character in input)
        {
            if (escaping)
            {
                current.Append(character);
                escaping = false;
                continue;
            }

            if (character == '\\' && quote != '\'')
            {
                escaping = true;
                continue;
            }

            if ((character == '"' || character == '\'') && (quote == '\0' || quote == character))
            {
                quote = quote == '\0' ? character : '\0';
                continue;
            }

            if (char.IsWhiteSpace(character) && quote == '\0')
            {
                if (current.Length > 0)
                {
                    arguments.Add(current.ToString());
                    current.Clear();
                }

                continue;
            }

            current.Append(character);
        }

        if (escaping)
            current.Append('\\');

        if (quote != '\0')
            throw new FormatException("Unclosed quotation mark.");

        if (current.Length > 0)
            arguments.Add(current.ToString());

        return arguments.ToArray();
    }

    private static void ShowHelp()
    {
        Console.WriteLine();
        WriteColor("  COMMANDS\n", ConsoleColor.White);
        WriteColor("  ──────────────────────────────────────────────────────────\n", ConsoleColor.DarkGray);

        var descriptions = new (string Name, string Description)[]
        {
            ("help", "Show this command list"),
            ("clear", "Clear the terminal screen"),
            ("echo <text>", "Print text to the terminal"),
            ("date", "Show the current date"),
            ("time", "Show the current time"),
            ("whoami", "Show the current user"),
            ("hostname", "Show the computer name"),
            ("pwd", "Show the current directory"),
            ("history", "Show previously entered commands"),
            ("theme <color>", "Change the interface accent color"),
            ("about", "About Konsole"),
            ("version", "Show the Konsole version"),
            ("exit", "Close Konsole")
        };

        foreach (var item in descriptions)
        {
            Console.Write("  ");
            WriteColor(item.Name.PadRight(22), GetAccent());
            WriteColor(item.Description + "\n", ConsoleColor.Gray);
        }

        Console.WriteLine();
        WriteColor("  Tip: use ↑ and ↓ for command history, and Tab to complete commands.\n", ConsoleColor.DarkGray);
        Console.WriteLine();
    }

    private static void ShowHistory()
    {
        Console.WriteLine();

        if (History.Count == 0)
        {
            WriteColor("  No commands in history yet.\n", ConsoleColor.DarkGray);
            return;
        }

        for (var index = 0; index < History.Count; index++)
        {
            WriteColor($"  {index + 1,3}  ", ConsoleColor.DarkGray);
            WriteLine(History[index]);
        }

        Console.WriteLine();
    }

    private static void ShowAbout()
    {
        Console.WriteLine();
        WriteColor("  Konsole", ConsoleColor.White);
        WriteColor($" v{Version}\n", ConsoleColor.DarkGray);
        WriteColor("  A lightweight, interactive command interface.\n", ConsoleColor.Gray);
        WriteColor("  Built with C# and .NET.\n", ConsoleColor.Gray);
        Console.WriteLine();
    }

    private static void SetTheme(string[] args)
    {
        if (args.Length == 0)
        {
            WriteColor($"  Current theme: {CurrentTheme}\n", GetAccent());
            WriteColor("  Available: cyan, green, blue, magenta, yellow, white\n", ConsoleColor.DarkGray);
            return;
        }

        var availableThemes = new[] { "cyan", "green", "blue", "magenta", "yellow", "white" };
        var requested = args[0].ToLowerInvariant();

        if (!availableThemes.Contains(requested))
        {
            WriteError($"Unknown theme: {requested}");
            WriteColor("  Available: " + string.Join(", ", availableThemes) + "\n", ConsoleColor.DarkGray);
            return;
        }

        CurrentTheme = requested;
        WriteColor($"  Theme changed to {CurrentTheme}.\n", GetAccent());
    }

    private static ConsoleColor GetAccent()
    {
        return CurrentTheme switch
        {
            "green" => ConsoleColor.Green,
            "blue" => ConsoleColor.Blue,
            "magenta" => ConsoleColor.Magenta,
            "yellow" => ConsoleColor.Yellow,
            "white" => ConsoleColor.White,
            _ => ConsoleColor.Cyan
        };
    }

    private static void WriteLine(string value)
    {
        Console.Write("  ");
        Console.WriteLine(value);
    }

    private static void WriteError(string value)
    {
        Console.Write("  ");
        WriteColor("error", ConsoleColor.Red);
        WriteColor("  " + value + "\n", ConsoleColor.Gray);
    }

    private static void WriteColor(string value, ConsoleColor color)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(value);
        Console.ForegroundColor = previous;
    }
}
