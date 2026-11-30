using PgSqlParser;
using QueryAI.Infrastructure.Tests.Support;

namespace QueryAI.Infrastructure.Tests.Rewrite;

public sealed class ProjectionRewriteTests
{
    private static string Rewritten(string statement, params string[] blocked)
    {
        var result = Validator.Validate(statement, blocked);
        result.Rejection.ShouldBeNull(result.Rejection?.Message);
        Parser.Parse(result.Accepted!.Statement).TryGetValue(out var tree, out _).ShouldBeTrue();
        tree!.Stmts.Count.ShouldBe(1);
        return result.Accepted.Statement;
    }

    [Fact]
    public void Every_table_becomes_a_projection_of_its_columns_in_order() =>
        Rewritten("select c.nome from loja.clientes c")
            .ShouldBe("SELECT c.nome FROM (SELECT id, nome, email, cidade FROM loja.clientes) c");

    [Fact]
    public void Blocked_columns_are_left_out() =>
        Rewritten("select nome from loja.clientes", "loja.clientes.email")
            .ShouldBe("SELECT nome FROM (SELECT id, nome, cidade FROM loja.clientes) clientes");

    [Fact]
    public void Only_is_preserved() =>
        Rewritten("select id from only loja.clientes").ShouldContain("FROM ONLY loja.clientes");

    [Fact]
    public void Named_subqueries_are_not_rewritten()
    {
        var text = Rewritten("with clientes as (select id from loja.clientes) select id from clientes");

        text.Split("FROM loja.clientes").Length.ShouldBe(2);
        text.ShouldEndWith("FROM clientes");
    }

    [Fact]
    public void Subqueries_joins_and_sets_are_all_rewritten()
    {
        var text = Rewritten(
            "select id from loja.clientes union select c.id from loja.clientes c join loja.pedidos p on p.cliente_id = c.id where exists (select 1 from loja.resumo_pedidos)");

        text.Split("(SELECT id, nome, email, cidade FROM loja.clientes)").Length.ShouldBe(3);
        text.ShouldContain("(SELECT id, cliente_id, total, criado_em FROM loja.pedidos) p");
        text.ShouldContain("(SELECT pedido_id, cliente, total FROM loja.resumo_pedidos) resumo_pedidos");
    }

    [Fact]
    public void Names_that_need_quotes_are_quoted() =>
        Rewritten("select valor from \"Loja X\".\"Itens Ç\"")
            .ShouldBe("SELECT valor FROM (SELECT \"Nome Completo\", valor FROM \"Loja X\".\"Itens Ç\") \"Itens Ç\"");

    [Fact]
    public void Literals_are_not_changed() =>
        Rewritten("select 'loja.clientes; drop' as x, 'it''s' as y, E'a\\nb' as z from loja.pedidos")
            .ShouldContain("'loja.clientes; drop'");
}
