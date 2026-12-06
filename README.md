# Konsole

A lightweight, interactive command-line interface built with C# and .NET 10.

## Features

- Colored terminal interface
- Interactive command prompt
- Command history with Up and Down arrow keys
- Tab completion for built-in commands
- Quoted arguments
- Changeable accent themes
- No external package dependencies

## Requirements

- .NET 10 SDK

## Build

```powershell
dotnet build -c Release
```

## Run

```powershell
dotnet run
```

## Publish

Create a self-contained Windows x64 build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

## Commands

| Command | Description |
| --- | --- |
| `help` | Show available commands |
| `clear` / `cls` | Clear the screen |
| `echo <text>` | Print text |
| `date` | Show the current date |
| `time` | Show the current time |
| `whoami` | Show the current user |
| `hostname` | Show the computer name |
| `pwd` | Show the current directory |
| `history` | Show command history |
| `theme <color>` | Change the accent color |
| `about` | Show application information |
| `version` | Show the version |
| `exit` | Close Konsole |

Available themes: `cyan`, `green`, `blue`, `magenta`, `yellow`, and `white`.

## License

See [LICENSE](LICENSE) if one is added to this repository.
