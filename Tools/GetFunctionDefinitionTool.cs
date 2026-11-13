using MCP.Services;
using Microsoft.Data.SqlClient;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text;

namespace MCP.Tools;

[McpServerToolType]
public class GetFunctionDefinitionTool
{
    private readonly IConnectionStringProvider _connectionStringProvider;

    public GetFunctionDefinitionTool(IConnectionStringProvider connectionStringProvider)
    {
        _connectionStringProvider = connectionStringProvider;
    }

    [McpServerTool, Description("Gets the full definition (CREATE script) of one or more scalar or table-valued functions. Pass multiple names to fetch them all in a single call.")]
    public async Task<string> GetFunctionDefinition(string[] functionNames)
    {
        await using var conn = new SqlConnection(_connectionStringProvider.GetConnectionString());
        await conn.OpenAsync();

        var sb = new StringBuilder();

        foreach (var functionName in functionNames)
        {
            var (schema, name) = SqlNaming.Parse(functionName);

            var sql = schema != null
                ? @"SELECT sm.definition FROM sys.sql_modules sm
INNER JOIN sys.objects o ON sm.object_id = o.object_id
INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
WHERE s.name = @schema AND o.name = @name AND o.type IN ('FN','IF','TF','FS','FT')"
                : @"SELECT sm.definition FROM sys.sql_modules sm
INNER JOIN sys.objects o ON sm.object_id = o.object_id
WHERE o.name = @name AND o.type IN ('FN','IF','TF','FS','FT')";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@name", name);
            if (schema != null)
                cmd.Parameters.AddWithValue("@schema", schema);

            var result = await cmd.ExecuteScalarAsync();

            if (functionNames.Length > 1)
                sb.AppendLine($"-- {functionName} --");

            sb.AppendLine(result?.ToString() ?? $"Function '{functionName}' not found.");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
