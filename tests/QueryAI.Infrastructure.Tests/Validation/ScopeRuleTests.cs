using QueryAI.Domain.Querying.Enums;
using QueryAI.Infrastructure.Tests.Support;

namespace QueryAI.Infrastructure.Tests.Validation;

public sealed class ScopeRuleTests
{
    private const string Email = "loja.clientes.email";

    private static void ShouldReject(string statement, RejectionCode expected, string? item = null)
    {
        var result = Validator.Validate(statement, Email);

        result.Accepted.ShouldBeNull($"accepted: {statement} => {result.Accepted?.Statement}");
        result.Rejection!.Code.ShouldBe(expected, $"{statement}: {result.Rejection.Message}");
        if (item is not null)
        {
            result.Rejection.Item.ShouldBe(item, statement);
        }
    }

    [Theory]
    [InlineData("select email from loja.clientes")]
    [InlineData("select c.email from loja.clientes c")]
    [InlineData("select email as nome from loja.clientes")]
    [InlineData("select upper(c.email) from loja.clientes c")]
    [InlineData("select nome from loja.clientes where email like 'a%'")]
    [InlineData("select c.nome from loja.clientes c join loja.pedidos p on p.cliente_id = c.id and c.email <> ''")]
    [InlineData("select count(*) from loja.clientes group by email")]
    [InlineData("select nome from loja.clientes order by email")]
    [InlineData("select nome from loja.clientes group by nome having max(email) > 'a'")]
    [InlineData("select (select email from loja.clientes limit 1) as x")]
    [InlineData("select 1 where exists (select 1 from loja.clientes where email = 'a')")]
    [InlineData("with x as (select email from loja.clientes) select 1 from x")]
    [InlineData("select nome from loja.clientes union select email from loja.clientes")]
    [InlineData("select sum(1) over (partition by email) from loja.clientes")]
    [InlineData("select email from loja.clientes c join rh.clientes r on r.id = c.id")]
    [InlineData("select x.email from (select nome from loja.clientes) x")]
    public void A_blocked_column_cannot_be_used_anywhere(string statement) =>
        ShouldReject(statement, RejectionCode.ItemBlocked, Email);

    [Theory]
    [InlineData("select * from loja.clientes")]
    [InlineData("table loja.clientes")]
    [InlineData("select c.* from loja.clientes c")]
    [InlineData("select clientes.* from loja.clientes")]
    [InlineData("select * from loja.clientes c join loja.pedidos p on p.cliente_id = c.id")]
    [InlineData("select * from (select nome from loja.clientes) x")]
    [InlineData("with x as (select * from loja.clientes) select 1 from x")]
    [InlineData("select j.* from (loja.clientes c join loja.pedidos p on p.cliente_id = c.id) as j")]
    [InlineData("select c from loja.clientes c")]
    [InlineData("select row_to_json(c) from loja.clientes c")]
    [InlineData("select to_jsonb(clientes) from loja.clientes")]
    [InlineData("select count(c) from loja.clientes c")]
    [InlineData("select c::text from loja.clientes c")]
    [InlineData("select j from (loja.clientes c join loja.pedidos p on p.cliente_id = c.id) as j")]
    [InlineData("select 1 from rh.clientes r natural join loja.clientes l")]
    [InlineData("select 1 from loja.clientes c natural join loja.pedidos p")]
    [InlineData("select 1 from loja.clientes join rh.clientes r using (email)")]
    public void Forms_that_could_include_a_blocked_column_are_refused(string statement) =>
        ShouldReject(statement, RejectionCode.ItemBlocked, Email);

    [Theory]
    [InlineData("select c.row_to_json from loja.clientes c")]
    [InlineData("select c.to_json from loja.clientes c")]
    [InlineData("select p.inexistente from loja.pedidos p")]
    [InlineData("select 1 from loja.pedidos p where p.pg_typeof is not null")]
    public void Qualified_names_must_be_columns_of_the_table(string statement) =>
        ShouldReject(statement, RejectionCode.ItemNotInStructure);

    [Theory]
    [InlineData("select 1 from loja.clientes x, rh.clientes x")]
    [InlineData("select 1 from loja.clientes, rh.clientes")]
    [InlineData("select 1 from loja.pedidos p where exists (select 1 from rh.clientes p)")]
    [InlineData("select loja.clientes.nome from loja.clientes")]
    [InlineData("select loja.pedidos.* from loja.pedidos")]
    public void Ambiguous_names_and_three_part_references_are_refused(string statement) =>
        ShouldReject(statement, RejectionCode.UnsupportedConstruct);

    [Theory]
    [InlineData("select nome from loja.clientes")]
    [InlineData("select c.nome, count(*) from loja.clientes c join loja.pedidos p on p.cliente_id = c.id group by c.nome")]
    [InlineData("select r.email from loja.clientes c join rh.clientes r on r.id = c.id")]
    [InlineData("select * from loja.pedidos")]
    [InlineData("select p.* from loja.clientes c join loja.pedidos p on p.cliente_id = c.id")]
    [InlineData("select email from rh.clientes")]
    [InlineData("select * from rh.clientes")]
    [InlineData("select 1 from loja.pedidos join rh.clientes using (id)")]
    [InlineData("select count(*) from loja.clientes")]
    [InlineData("with clientes as (select nome from loja.clientes) select nome from clientes")]
    [InlineData("select nome from loja.clientes where id in (select cliente_id from loja.pedidos)")]
    [InlineData("select 1 from loja.pedidos p where exists (select 1 from loja.pedidos p)")]
    public void Queries_that_avoid_blocked_data_are_accepted(string statement)
    {
        var result = Validator.Validate(statement, Email);

        result.Rejection.ShouldBeNull($"{statement}: {result.Rejection?.Message}");
        result.Accepted!.Statement.ShouldNotContain("FROM loja.clientes) email");
        result.Accepted.Statement.Split("nome, email").Length.ShouldBe(1);
    }

    [Theory]
    [InlineData("select 1 from loja.clientes")]
    [InlineData("select count(*) from loja.clientes c")]
    public void A_blocked_object_cannot_be_used(string statement)
    {
        var result = Validator.Validate(statement, "loja.clientes");

        result.Rejection!.Code.ShouldBe(RejectionCode.ItemBlocked);
        result.Rejection.Item.ShouldBe("loja.clientes");
    }

    [Fact]
    public void An_object_with_every_column_blocked_cannot_be_used()
    {
        var result = Validator.Validate("select count(*) from rh.clientes", "rh.clientes.id", "rh.clientes.email");

        result.Rejection!.Code.ShouldBe(RejectionCode.ItemBlocked);
    }
}
