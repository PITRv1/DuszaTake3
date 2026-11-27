namespace DuszaTake3.ViewModels;

public enum ConsoleLogType
{
    Info,
    Config,
    Run,
    Error,
    Print
}

public record ConsoleEntry(string Message, ConsoleLogType Type);
