using File_System.Enums;

namespace File_System.Classes;

public class Terminal
{
    public FileSystem fileSystem = new FileSystem("/");
    private string[] _currentArgs = Array.Empty<string>();

    public Terminal()
	{ }

	public void Start()
	{
        Console.WriteLine("Welcome to File System Simulator. Type a command to begin.");
        while (true)
        {
            Console.Write($"{fileSystem.currentDirectory._path} > ");
            TerminalCommand? currentCommand = null;

            while (currentCommand is null)
            {
                currentCommand = GetCommand();
            }

            try
            {
                Action DirectoryMethod = CommandToMethod((TerminalCommand)currentCommand);
                DirectoryMethod.Invoke();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }
    }

    public TerminalCommand? GetCommand()
    {
        string input = Console.ReadLine()?.Trim() ?? "";
        if (string.IsNullOrEmpty(input)) return null;

        string[] parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return null;

        string commandStr = parts[0];
        _currentArgs = parts.Skip(1).ToArray();

        if (Enum.TryParse<TerminalCommand>(commandStr, true, out TerminalCommand terminalCommand))
        {
            return terminalCommand;
        }

        Console.WriteLine($"Unknown command: {commandStr}");
        return null;
    }

    public Action CommandToMethod(TerminalCommand command) => command switch
    {
        TerminalCommand.CD => MoveDirectory,
        TerminalCommand.LS => List,
        TerminalCommand.TOUCH => CreateFile,
        TerminalCommand.MKDIR => CreateDirectory,
        TerminalCommand.CAT => GetContent,
        TerminalCommand.VIM => Vim,
        _ => () => throw new NotImplementedException()
    };

    public void MoveDirectory()
    {
        if (_currentArgs.Length == 0)
        {
            // Go to root if no args provided (optional behavior, or just do nothing)
            fileSystem.currentDirectory = fileSystem.rootDirectory;
            return;
        }

        string target = _currentArgs[0];

        if (target == "..")
        {
            if (fileSystem.currentDirectory.Parent != null)
            {
                fileSystem.currentDirectory = fileSystem.currentDirectory.Parent;
            }
            return;
        }

        if (target == "/")
        {
            fileSystem.currentDirectory = fileSystem.rootDirectory;
            return;
        }

        var dir = fileSystem.currentDirectory.GetChildDirectory(target);
        if (dir != null)
        {
            fileSystem.currentDirectory = dir;
        }
        else
        {
            Console.WriteLine($"Directory not found: {target}");
        }
    }

    public void List()
    {
        fileSystem.currentDirectory.ListDirectoriesAndFiles();
    }

    public void CreateFile()
    {
        if (_currentArgs.Length == 0)
        {
            Console.WriteLine("Usage: touch <filename>");
            return;
        }
        try
        {
            fileSystem.currentDirectory.CreateFile(_currentArgs[0]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }

    public void CreateDirectory()
    {
        if (_currentArgs.Length == 0)
        {
            Console.WriteLine("Usage: mkdir <dirname>");
            return;
        }
        try
        {
            fileSystem.currentDirectory.CreateDirectory(_currentArgs[0]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }

    public void GetContent()
    {
        if (_currentArgs.Length == 0)
        {
            Console.WriteLine("Usage: cat <filename>");
            return;
        }
        var file = fileSystem.currentDirectory.GetFile(_currentArgs[0]);
        if (file != null)
        {
            Console.WriteLine(file.GetContents());
        }
        else
        {
            Console.WriteLine($"File not found: {_currentArgs[0]}");
        }
    }

    public void Vim()
    {
        if (_currentArgs.Length == 0)
        {
            Console.WriteLine("Usage: vim <filename>");
            return;
        }

        string fileName = _currentArgs[0];
        var file = fileSystem.currentDirectory.GetFile(fileName);
        string content = "";

        if (file == null)
        {
            // Create new file buffer
            content = "";
        }
        else
        {
            content = file.GetContents();
        }

        // Vim Simulation Loop
        bool inVim = true;
        bool insertMode = false;
        string statusMessage = "";

        while (inVim)
        {
            Console.Clear();
            Console.WriteLine($"--- VIM: {fileName} ---");
            Console.WriteLine(content);
            Console.WriteLine("\n-----------------------");
            
            if (!string.IsNullOrEmpty(statusMessage))
            {
                Console.WriteLine($"[{statusMessage}]");
                statusMessage = ""; // Clear after displaying once
            }

            if (insertMode)
            {
                Console.WriteLine("-- INSERT -- (Press ESC to exit)");
                
                var keyInfo = Console.ReadKey(intercept: true);
                if (keyInfo.Key == ConsoleKey.Escape)
                {
                    insertMode = false;
                }
                else if (keyInfo.Key == ConsoleKey.Backspace)
                {
                    if (content.Length > 0)
                    {
                        // Handle newline deletion simply by removing the char
                        // (If it was \n, it joins lines)
                        content = content[..^1];
                    }
                }
                else if (keyInfo.Key == ConsoleKey.Enter)
                {
                    content += "\n";
                }
                else
                {
                    // Append regular characters
                    content += keyInfo.KeyChar;
                }
            }
            else
            {
                Console.WriteLine("-- COMMAND -- (Type :w, :q, :wq, or i for insert)");
                
                var keyInfo = Console.ReadKey(intercept: true);
                
                if (keyInfo.KeyChar == 'i')
                {
                    insertMode = true;
                }
                else if (keyInfo.KeyChar == ':')
                {
                    Console.Write(":");
                    string? cmd = Console.ReadLine();
                    
                    if (cmd == "w")
                    {
                        if (file == null)
                        {
                            try
                            {
                                fileSystem.currentDirectory.CreateFile(fileName, content);
                                file = fileSystem.currentDirectory.GetFile(fileName);
                                statusMessage = "File saved.";
                            }
                            catch (Exception e)
                            {
                                statusMessage = $"Error saving: {e.Message}";
                            }
                        }
                        else
                        {
                            file.SetContent(content);
                            statusMessage = "File saved.";
                        }
                    }
                    else if (cmd == "q")
                    {
                        inVim = false;
                    }
                    else if (cmd == "wq")
                    {
                        if (file == null)
                        {
                            try
                            {
                                fileSystem.currentDirectory.CreateFile(fileName, content);
                                statusMessage = "File saved.";
                            }
                            catch (Exception e)
                            {
                                statusMessage = $"Error saving: {e.Message}";
                                continue; 
                            }
                        }
                        else
                        {
                            file.SetContent(content);
                        }
                        inVim = false;
                    }
                    else
                    {
                        statusMessage = "Unknown command. Try :w, :q, :wq";
                    }
                }
            }
        }
        Console.Clear();
    }
}
