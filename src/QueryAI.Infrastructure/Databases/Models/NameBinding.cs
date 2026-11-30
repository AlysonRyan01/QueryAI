using QueryAI.Domain.Querying.Models;

namespace QueryAI.Infrastructure.Databases.Models;

internal sealed class NameBinding
{
    public HashSet<ScopeObject> DirectTables { get; } = [];

    public HashSet<ScopeObject> Tables { get; } = [];

    public bool HasOtherSource { get; set; }
}
