using System.Text.Encodings.Web;
using System.Text.Json;

namespace QueryAI.Application.Conversations.Policies;

public static class ExplanationInput
{
    public const int MaxRows = 50;
    public const int MaxCellCharacters = 500;
    public const int MaxRowsCharacters = 20_000;

    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static (string Content, int Rows) Build(
        string question,
        string sql,
        IReadOnlyList<string> columns,
        IReadOnlyList<IReadOnlyList<string?>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var selected = new List<List<string?>>();
        var characters = 2;
        foreach (var row in rows.Take(MaxRows))
        {
            var shortened = row.Select(Shorten).ToList();
            characters += JsonSerializer.Serialize(shortened, Json).Length + (selected.Count > 0 ? 1 : 0);
            if (characters > MaxRowsCharacters)
            {
                break;
            }

            selected.Add(shortened);
        }

        var content = JsonSerializer.Serialize(new { question, sql, columns, rows = selected }, Json);
        return (content, selected.Count);
    }

    private static string? Shorten(string? cell)
    {
        if (cell is null || cell.Length <= MaxCellCharacters)
        {
            return cell;
        }

        var length = MaxCellCharacters - 1;
        if (char.IsHighSurrogate(cell[length - 1]))
        {
            length--;
        }

        return string.Concat(cell.AsSpan(0, length), "…");
    }
}
