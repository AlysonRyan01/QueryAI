using QueryAI.Infrastructure.Tests.Support;

namespace QueryAI.Infrastructure.Tests.Validation;

public sealed class AcceptedStatementTests
{
    [Theory]
    [InlineData("SELECT 1")]
    [InlineData("select c.nome, count(*) as pedidos from loja.clientes c join loja.pedidos p on p.cliente_id = c.id group by c.nome order by pedidos desc limit 5")]
    [InlineData("SELECT * FROM loja.clientes;")]
    [InlineData("table loja.clientes")]
    [InlineData("SELECT * FROM ONLY loja.clientes")]
    [InlineData("with gastos as (select cliente_id, sum(total) as total from loja.pedidos group by cliente_id) select c.nome, g.total from gastos g join loja.clientes c on c.id = g.cliente_id")]
    [InlineData("with recursive n(i) as (select 1 union all select i + 1 from n where i < 10) select i from n")]
    [InlineData("with a as (select 1 as x), b as (select x from a) select x from b")]
    [InlineData("select id from loja.clientes union select id from loja.pedidos intersect select 1 except select 2")]
    [InlineData("values (1, 'a'), (2, 'b')")]
    [InlineData("select nome from loja.clientes where id in (select cliente_id from loja.pedidos where total > 10) and exists (select 1)")]
    [InlineData("select cliente_id, row_number() over (partition by cliente_id order by criado_em desc), sum(total) over w from loja.pedidos window w as (order by id rows between 1 preceding and current row)")]
    [InlineData("select date_trunc('month', criado_em) as mes, round(avg(total), 2), count(distinct cliente_id) filter (where total > 0), percentile_cont(0.5) within group (order by total) from loja.pedidos group by 1 having count(*) > 1 order by 1 desc nulls last")]
    [InlineData("select coalesce(nome, '-'), upper(cidade), substring(nome from 1 for 3), trim(both from nome), position('a' in nome), extract(year from now()), current_date - interval '30 days' from loja.clientes")]
    [InlineData("select cast(total as numeric(10, 2)), total::text, '2026-01-01'::date, array[1, 2]::int[], (array[1, 2])[1], true::boolean from loja.pedidos")]
    [InlineData("select case when total between 1 and 10 then 'baixo' else 'alto' end, greatest(total, 0), nullif(total, 0), total is null, total is distinct from 0 from loja.pedidos")]
    [InlineData("select nome from loja.clientes where nome ilike 'a%' and cidade like 'S%' escape '!' order by nome collate \"C\" offset 5")]
    [InlineData("select jsonb_build_object('nome', nome) ->> 'nome', pg_catalog.lower(nome) from loja.clientes")]
    [InlineData("select cidade, count(*) from loja.clientes group by rollup (cidade)")]
    [InlineData("select \"Nome Completo\" from \"Loja X\".\"Itens Ç\" as \"meus itens\"")]
    [InlineData("select x.nome from (select nome from loja.clientes) as x")]
    [InlineData("select c.nome, u.total from loja.clientes c cross join lateral (select sum(p.total) as total from loja.pedidos p where p.cliente_id = c.id) u")]
    [InlineData("/* relatório */ SELECT 1 -- fim")]
    [InlineData("select ((1 + 2)) * -3, - total, not (total > 1 and (id = 1 or id = 2)) from loja.pedidos")]
    [InlineData("select distinct on (cliente_id) cliente_id, total from loja.pedidos order by cliente_id, total desc fetch first 3 rows only")]
    [InlineData("select 'a' || 'b', total ^ 2, total % 2, @ total, 'abc' ~* 'B', array[1] && array[2] from loja.pedidos")]
    [InlineData("select count(*) over (order by criado_em range between interval '1 day' preceding and current row exclude ties) from loja.pedidos")]
    [InlineData("select 1.50::numeric(10,2), 'x'::character varying(5), 1::double precision, now()::timestamp with time zone, 'a'::\"char\"::text")]
    [InlineData("select overlay(nome placing 'x' from 1 for 1), substring(nome similar 'a' escape '#'), position('a' in nome), trim(leading 'a' from nome), normalize(nome, nfc), criado_em at time zone 'UTC' from loja.clientes c join loja.pedidos p on p.cliente_id = c.id")]
    [InlineData("select a.id from loja.clientes a full outer join loja.pedidos b using (id) where a.id is null order by 1 asc nulls first")]
    [InlineData("with a as materialized (select 1 as x), b as not materialized (select x from a) select * from b limit all")]
    public void Read_statements_are_accepted(string statement)
    {
        var result = Validator.Validate(statement);

        result.Rejection.ShouldBeNull(result.Rejection?.Message);
        result.Accepted!.Statement.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Referenced_objects_are_reported_once()
    {
        var result = Validator.Validate(
            "select 1 from loja.clientes a, loja.clientes b where exists (select 1 from loja.pedidos)");

        result.Accepted!.ReferencedObjects.Select(o => o.FullName)
            .ShouldBe(["loja.clientes", "loja.pedidos"], ignoreOrder: true);
    }
}
