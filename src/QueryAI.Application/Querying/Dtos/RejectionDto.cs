using System.Text.Json;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Application.Querying.Dtos;

public sealed record RejectionDto(string Code, string Message, string? Item)
{
    public static RejectionDto From(Rejection rejection)
    {
        ArgumentNullException.ThrowIfNull(rejection);
        return new RejectionDto(
            JsonNamingPolicy.SnakeCaseLower.ConvertName(rejection.Code.ToString()),
            rejection.Message,
            rejection.Item);
    }
}
