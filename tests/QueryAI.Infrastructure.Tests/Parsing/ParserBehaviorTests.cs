using PgSqlParser;

namespace QueryAI.Infrastructure.Tests.Parsing;

public sealed class ParserBehaviorTests
{
    private static ParseResult Parse(string statement)
    {
        Parser.Parse(statement).TryGetValue(out var tree, out var error).ShouldBeTrue(error?.Message);
        return tree!;
    }

    private static string Deparse(ParseResult tree)
    {
        tree.Deparse().TryGetValue(out var text, out var error).ShouldBeTrue(error?.Message);
        return text!;
    }

    [Fact]
    public void The_native_library_parses_with_the_postgresql_grammar()
    {
        var tree = Parse("SELECT 1");

        tree.Stmts.Count.ShouldBe(1);
        tree.Stmts[0].Stmt.Unwrap().ShouldBeOfType<SelectStmt>();
    }

    [Theory]
    [InlineData("selec 1")]
    [InlineData("select 'sem fim")]
    [InlineData("select (1")]
    public void Invalid_text_is_reported_as_an_error(string statement) =>
        Parser.Parse(statement).TryGetValue(out _, out _).ShouldBeFalse();

    [Theory]
    [InlineData("select 1; select 2", 2)]
    [InlineData("select 1; drop table a.b", 2)]
    [InlineData("select 1 /* ; drop table a.b */", 1)]
    [InlineData("select ';' as a", 1)]
    [InlineData("select 1;", 1)]
    [InlineData("-- somente comentario", 0)]
    [InlineData("", 0)]
    public void Statements_are_counted(string statement, int expected) =>
        Parse(statement).Stmts.Count.ShouldBe(expected);

    [Theory]
    [InlineData("select * from (select x from s.alvo) t")]
    [InlineData("with c as (select x from s.alvo) select * from c")]
    [InlineData("select 1 where exists (select 1 from s.alvo)")]
    [InlineData("select 1 from s.outra o where o.id in (select id from s.alvo)")]
    [InlineData("select (select max(x) from s.alvo) as m")]
    [InlineData("select 1 from s.outra o join s.alvo a on a.id = o.id")]
    [InlineData("select 1 from s.outra union select 1 from s.alvo")]
    [InlineData("select case when exists (select 1 from s.alvo) then 1 end")]
    [InlineData("select sum(1) over (order by (select 1 from s.alvo))")]
    [InlineData("select 1 order by (select 1 from s.alvo)")]
    [InlineData("select 1 limit (select count(*) from s.alvo)")]
    [InlineData("values ((select x from s.alvo))")]
    [InlineData("select array(select x from s.alvo)")]
    [InlineData("select 1 from s.outra group by (select x from s.alvo) having (select true from s.alvo)")]
    [InlineData("select 1 from (values (1)) v(a) join lateral (select x from s.alvo) l on true")]
    [InlineData("select count(*) filter (where exists (select 1 from s.alvo)) from s.outra")]
    [InlineData("table s.alvo")]
    [InlineData("with c as (delete from s.alvo returning *) select 1")]
    public void Walking_the_tree_reaches_every_table(string statement)
    {
        var tables = Parse(statement).Walk()
            .Select(visit => visit.Node)
            .OfType<RangeVar>()
            .Select(table => table.Relname)
            .ToList();

        tables.ShouldContain("alvo");
    }

    [Fact]
    public void Walking_the_tree_reaches_columns_functions_and_stars()
    {
        var nodes = Parse(
                "select c.*, pg_catalog.lower(c.nome) from s.clientes c where c.id = (select max(p.cliente_id) from s.pedidos p)")
            .Walk()
            .Select(visit => visit.Node)
            .ToList();

        nodes.OfType<A_Star>().ShouldHaveSingleItem();
        nodes.OfType<ColumnRef>().Count().ShouldBeGreaterThanOrEqualTo(4);
        nodes.OfType<FuncCall>()
            .Select(call => string.Join('.', call.Funcname.Select(part => part.String.Sval)))
            .ShouldBe(["pg_catalog.lower", "max"], ignoreOrder: true);
    }

    [Fact]
    public void Quoted_names_keep_their_exact_spelling()
    {
        var table = Parse("select 1 from \"Loja X\".\"Itens Ç\" as \"A b\"").Walk()
            .Select(visit => visit.Node)
            .OfType<RangeVar>()
            .Single();

        table.Schemaname.ShouldBe("Loja X");
        table.Relname.ShouldBe("Itens Ç");
        table.Alias.Aliasname.ShouldBe("A b");
    }

    [Fact]
    public void A_table_can_be_replaced_by_a_subquery_and_written_back()
    {
        var tree = Parse(
            "select c.*, p.total from loja.clientes c left join loja.resumo p on p.cliente_id = c.id where exists (select 1 from loja.pedidos)");

        tree.Rewrite(visit =>
        {
            if (visit.Node is not RangeVar table || table.Schemaname.Length == 0)
            {
                return NodeEdit.Keep;
            }

            var alias = table.Alias?.Aliasname ?? table.Relname;
            var wrapper = Parse($"select 1 from (select id, nome from {table.Schemaname}.{table.Relname}) as {alias}");
            return NodeEdit.ReplaceWith(wrapper.Stmts[0].Stmt.SelectStmt.FromClause[0].RangeSubselect);
        });
        var written = Deparse(tree);

        var reparsed = Parse(written);
        var tables = reparsed.Walk().Select(visit => visit.Node).OfType<RangeVar>().ToList();
        tables.Select(t => t.Relname).ShouldBe(["clientes", "resumo", "pedidos"]);
        tables.ShouldAllBe(t => t.Schemaname == "loja");
        reparsed.Walk().Select(visit => visit.Node).OfType<RangeSubselect>()
            .Select(s => s.Alias.Aliasname)
            .ShouldBe(["c", "p", "pedidos"]);
        written.ShouldContain("SELECT id, nome FROM loja.clientes");
    }

    [Theory]
    [InlineData("SELECT 'a''b', E'c\\n', $$d$$, \"E f\" FROM s.t")]
    [InlineData("WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 3) SELECT i FROM n")]
    [InlineData("SELECT a FROM s.t WHERE (a OR b) AND NOT c ORDER BY a DESC NULLS LAST LIMIT 5 OFFSET 2")]
    [InlineData("SELECT sum(x) OVER (PARTITION BY y ORDER BY z ROWS BETWEEN 1 PRECEDING AND CURRENT ROW) FROM s.t")]
    [InlineData("SELECT CAST(x AS numeric(10, 2)), x::text, ARRAY[1, 2], (1, 2) = (3, 4) FROM s.t")]
    [InlineData("SELECT * FROM ONLY s.t")]
    public void Writing_a_tree_back_preserves_its_meaning(string statement)
    {
        var original = Parse(statement);

        var reparsed = Parse(Deparse(original));

        reparsed.EqualsIgnoringLocations(original).ShouldBeTrue();
    }
}
