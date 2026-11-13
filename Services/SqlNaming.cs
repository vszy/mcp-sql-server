namespace MCP.Services;

public static class SqlNaming
{
    public static (string? Schema, string Name) Parse(string objectName)
    {
        var parts = objectName.Split('.', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2
            ? (parts[0].Trim('[', ']'), parts[1].Trim('[', ']'))
            : (null, objectName.Trim('[', ']'));
    }
}
