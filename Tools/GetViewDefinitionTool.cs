using MCP.Services;
using Microsoft.Data.SqlClient;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text;

namespace MCP.Tools;

[McpServerToolType]
public class GetViewDefinitionTool
{
    private readonly IConnectionStringProvider _connectionStringProvider;

    public GetViewDefinitionTool(IConnectionStringProvider connectionStringProvider)
    {
        _connectionStringProvider = connectionStringProvider;
    }

    [McpServerTool, Description("Gets the full definition (CREATE script) of one or more views. Pass multiple names to fetch them all in a single call.")]
    public async Task<string> GetViewDefinition(string[] viewNames)
    {
        await using var conn = new SqlConnection(_connectionStringProvider.GetConnectionString());
        await conn.OpenAsync();

        var sb = new StringBuilder();

        foreach (var viewName in viewNames)
        {
            var (schema, name) = SqlNaming.Parse(viewName);

            var sql = schema != null
                ? @"SELECT sm.definition FROM sys.sql_modules sm
INNER JOIN sys.views v ON sm.object_id = v.object_id
INNER JOIN sys.schemas s ON v.schema_id = s.schema_id
WHERE s.name = @schema AND v.name = @name"
                : @"SELECT sm.definition FROM sys.sql_modules sm
INNER JOIN sys.views v ON sm.object_id = v.object_id
WHERE v.name = @name";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@name", name);
            if (schema != null)
                cmd.Parameters.AddWithValue("@schema", schema);

            var result = await cmd.ExecuteScalarAsync();

            if (viewNames.Length > 1)
                sb.AppendLine($"-- {viewName} --");

            sb.AppendLine(result?.ToString() ?? $"View '{viewName}' not found.");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
