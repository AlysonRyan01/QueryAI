using System.Text.Encodings.Web;
using System.Text.Json;
using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Application.Questions.Policies;

public static class StructureContext
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string TableList(string question, IReadOnlyList<ScopeObject> objects) =>
        JsonSerializer.Serialize(
            new { question, tables = objects.Select(o => new { name = o.FullName, kind = KindOf(o) }) },
            Json);

    public static string Descriptions(IReadOnlyList<ScopeObject> objects, IReadOnlyList<string> unavailable) =>
        JsonSerializer.Serialize(new { tables = objects.Select(Describe), unavailable }, Json);

    public static string AnswerInput(string question, IReadOnlyList<ScopeObject> objects) =>
        JsonSerializer.Serialize(new { question, tables = objects.Select(Describe) }, Json);

    private static object Describe(ScopeObject item) => new
    {
        name = item.FullName,
        kind = KindOf(item),
        columns = item.AllowedColumns.Select(c => new { name = c.Name, type = c.DataType }),
    };

    private static string KindOf(ScopeObject item) => item.Kind == DatabaseObjectKind.View ? "view" : "table";
}
