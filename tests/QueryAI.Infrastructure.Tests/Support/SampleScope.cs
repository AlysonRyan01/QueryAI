using QueryAI.Domain.Querying.Models;
using QueryAI.Domain.Structures.Entities;
using QueryAI.Domain.Structures.Enums;
using QueryAI.Domain.Structures.Models;

namespace QueryAI.Infrastructure.Tests.Support;

internal static class SampleScope
{
    public static ExecutionScope Create(params string[] blocked)
    {
        var objects = new[]
        {
            Build("loja", "clientes", DatabaseObjectKind.Table, "id", "nome", "email", "cidade"),
            Build("loja", "pedidos", DatabaseObjectKind.Table, "id", "cliente_id", "total", "criado_em"),
            Build("loja", "resumo_pedidos", DatabaseObjectKind.View, "pedido_id", "cliente", "total"),
            Build("rh", "clientes", DatabaseObjectKind.Table, "id", "email"),
            Build("Loja X", "Itens Ç", DatabaseObjectKind.Table, "Nome Completo", "valor"),
        };

        foreach (var item in blocked)
        {
            var parts = item.Split('.');
            var databaseObject = objects.Single(o => o.SchemaName == parts[0] && o.Name == parts[1]);
            if (parts.Length == 2)
            {
                databaseObject.SetExclusion(true);
            }
            else
            {
                databaseObject.Columns.Single(c => c.Name == parts[2]).SetExclusion(true);
            }
        }

        return ExecutionScope.From(objects);
    }

    private static DatabaseObject Build(string schema, string name, DatabaseObjectKind kind, params string[] columns) =>
        DatabaseObject.Create(
            Guid.NewGuid(),
            new ObservedObject(schema, name, kind,
                columns.Select((column, index) => new ObservedColumn(column, "text", index + 1)).ToList()));
}
