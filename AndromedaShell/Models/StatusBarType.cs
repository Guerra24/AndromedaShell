namespace AndromedaShell.Models;

public enum StatusBarType
{
    None = 0,
    Left = 1 << 0,
    Right = 1 << 1,
    Full = Left | Right
}
