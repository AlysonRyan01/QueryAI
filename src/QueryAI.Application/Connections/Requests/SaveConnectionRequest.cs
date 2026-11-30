namespace QueryAI.Application.Connections.Requests;

public sealed class SaveConnectionRequest : ConnectionAccessRequest
{
    public string? Name { get; init; }

    public string? Description { get; init; }
}
