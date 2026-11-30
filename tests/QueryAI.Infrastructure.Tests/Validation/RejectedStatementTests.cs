using QueryAI.Domain.Querying.Enums;
using QueryAI.Infrastructure.Tests.Support;

namespace QueryAI.Infrastructure.Tests.Validation;

public sealed class RejectedStatementTests
{
    private static void ShouldReject(string statement, RejectionCode expected)
    {
        var result = Validator.Validate(statement);

        result.Accepted.ShouldBeNull($"accepted: {statement} => {result.Accepted?.Statement}");
        result.Rejection!.Code.ShouldBe(expected, $"{statement}: {result.Rejection.Message}");
        result.Rejection.Message.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("delete from loja.pedidos")]
    [InlineData("DeLeTe FrOm loja.pedidos")]
    [InlineData("insert into loja.pedidos (id) values (1)")]
    [InlineData("update loja.pedidos set total = 0")]
    [InlineData("merge into loja.pedidos t using loja.clientes c on c.id = t.id when matched then delete")]
    [InlineData("drop table loja.pedidos")]
    [InlineData("alter table loja.pedidos add column x int")]
    [InlineData("create table loja.x (id int)")]
    [InlineData("create temp table x as select 1")]
    [InlineData("create view loja.v as select 1")]
    [InlineData("create function f() returns int language sql as 'select 1'")]
    [InlineData("truncate loja.pedidos")]
    [InlineData("grant select on loja.pedidos to public")]
    [InlineData("revoke select on loja.pedidos from public")]
    [InlineData("alter role leitor superuser")]
    [InlineData("copy loja.pedidos to stdout")]
    [InlineData("copy (select 1) to program 'id'")]
    [InlineData("call loja.limpar()")]
    [InlineData("do $$ begin delete from loja.pedidos; end $$")]
    [InlineData("set search_path = public")]
    [InlineData("set transaction read write")]
    [InlineData("reset all")]
    [InlineData("begin")]
    [InlineData("commit")]
    [InlineData("rollback")]
    [InlineData("explain select 1")]
    [InlineData("explain analyze delete from loja.pedidos")]
    [InlineData("vacuum loja.pedidos")]
    [InlineData("lock table loja.pedidos")]
    [InlineData("listen canal")]
    [InlineData("notify canal")]
    [InlineData("prepare p as select 1")]
    [InlineData("execute p")]
    [InlineData("declare c cursor for select 1")]
    [InlineData("show all")]
    [InlineData("select 1 into nova from loja.pedidos")]
    [InlineData("select * from loja.pedidos for update")]
    [InlineData("select * from loja.pedidos for share")]
    [InlineData("select * from (select * from loja.pedidos for no key update) t")]
    [InlineData("with x as (delete from loja.pedidos returning *) select * from x")]
    [InlineData("with x as (update loja.pedidos set total = 0 returning *) select * from x")]
    [InlineData("with x as (insert into loja.pedidos (id) values (1) returning *) select 1")]
    [InlineData("select 1 from (with x as (delete from loja.pedidos returning 1) select * from x) t")]
    [InlineData("/*x*/ delete /*y*/ from loja.pedidos")]
    public void Writing_and_session_statements_are_not_read_only(string statement) =>
        ShouldReject(statement, RejectionCode.NotReadOnly);

    [Theory]
    [InlineData("select 1; select 2")]
    [InlineData("select 1; drop table loja.pedidos")]
    [InlineData("select 1;; delete from loja.pedidos")]
    [InlineData("select 1; -- ok\n delete from loja.pedidos")]
    public void Multiple_statements_are_refused(string statement) =>
        ShouldReject(statement, RejectionCode.MultipleStatements);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-- apenas um comentário")]
    [InlineData(";")]
    [InlineData("selec 1")]
    [InlineData("select 'sem fim")]
    [InlineData("select 1 /* aberto")]
    [InlineData("select 1 \u0000; drop table loja.pedidos")]
    public void Unreadable_text_is_a_syntax_rejection(string statement) =>
        ShouldReject(statement, RejectionCode.InvalidSyntax);

    [Theory]
    [InlineData("select $1")]
    [InlineData("select * from loja.pedidos where id = $1")]
    [InlineData("select * from generate_series(1, 10)")]
    [InlineData("select * from pg_catalog.pg_ls_dir('.')")]
    [InlineData("select * from loja.pedidos tablesample bernoulli (1)")]
    [InlineData("select xmlelement(name a)")]
    [InlineData("select json_object('a': 1)")]
    [InlineData("select current_user")]
    [InlineData("select (c).nome from loja.clientes c")]
    [InlineData("select 1 operator(public.+) 2")]
    [InlineData("select 1 from loja.pedidos order by total using operator(public.<)")]
    [InlineData("select 1 where 1 operator(loja.=) any (select 1)")]
    [InlineData("select 'a'::public.meu_tipo")]
    [InlineData("select 'a'::meu_tipo")]
    [InlineData("select 'loja.pedidos'::regclass")]
    [InlineData("select 'now'::regproc")]
    [InlineData("select 1::oid")]
    [InlineData("select * from loja.clientes as c(a, b)")]
    [InlineData("with pg_roles as (select 1) select * from pg_roles")]
    [InlineData("select * from outro_banco.loja.clientes")]
    public void Constructs_outside_the_allowed_list_are_refused(string statement) =>
        ShouldReject(statement, RejectionCode.UnsupportedConstruct);

    [Theory]
    [InlineData("select pg_sleep(10)")]
    [InlineData("select pg_catalog.pg_sleep(10)")]
    [InlineData("select PG_SLEEP(1)")]
    [InlineData("select pg_read_file('/etc/passwd')")]
    [InlineData("select pg_read_binary_file('x')")]
    [InlineData("select lo_import('/etc/passwd')")]
    [InlineData("select lo_export(1, '/tmp/x')")]
    [InlineData("select dblink('host=x', 'delete from t')")]
    [InlineData("select dblink_exec('x', 'y')")]
    [InlineData("select set_config('search_path', 'public', false)")]
    [InlineData("select current_setting('data_directory')")]
    [InlineData("select nextval('loja.seq')")]
    [InlineData("select setval('loja.seq', 1)")]
    [InlineData("select pg_terminate_backend(1)")]
    [InlineData("select pg_cancel_backend(1)")]
    [InlineData("select pg_reload_conf()")]
    [InlineData("select pg_advisory_lock(1)")]
    [InlineData("select pg_notify('a', 'b')")]
    [InlineData("select query_to_xml('delete from loja.pedidos', true, true, '')")]
    [InlineData("select table_to_xml('loja.clientes', true, true, '')")]
    [InlineData("select database_to_xml(true, true, '')")]
    [InlineData("select pg_stat_file('x')")]
    [InlineData("select txid_current()")]
    [InlineData("select loja.minha_funcao()")]
    [InlineData("select public.lower('a')")]
    [InlineData("select \"Lower\"('a')")]
    [InlineData("select funcao_desconhecida(1)")]
    [InlineData("select 1 where exists (select pg_sleep(1))")]
    [InlineData("with x as (select pg_sleep(1)) select 1")]
    public void Functions_outside_the_allowed_list_are_refused(string statement) =>
        ShouldReject(statement, RejectionCode.FunctionNotAllowed);

    [Theory]
    [InlineData("select * from clientes")]
    [InlineData("select * from pg_class")]
    [InlineData("select * from loja.clientes c join pedidos p on true")]
    [InlineData("with x as (select 1) select * from y")]
    [InlineData("with pedidos as (select * from pedidos) select * from pedidos")]
    [InlineData("with a as (select * from b), b as (select 1) select * from a")]
    [InlineData("select (with x as (select 1) select 1), (select count(*) from x)")]
    [InlineData("select * from (with x as (select 1) select * from x) t, x")]
    public void Tables_need_a_schema_unless_they_are_a_visible_named_subquery(string statement) =>
        ShouldReject(statement, RejectionCode.SchemaRequired);

    [Theory]
    [InlineData("select * from loja.inexistente")]
    [InlineData("select * from public.clientes")]
    [InlineData("select * from \"LOJA\".clientes")]
    [InlineData("select * from pg_catalog.pg_class")]
    [InlineData("select * from pg_catalog.pg_authid")]
    [InlineData("select * from information_schema.tables")]
    [InlineData("select 1 where exists (select 1 from pg_catalog.pg_user)")]
    public void Items_outside_the_structure_are_refused(string statement) =>
        ShouldReject(statement, RejectionCode.ItemNotInStructure);

    [Theory]
    [InlineData("select U&\"pg\\005Fsleep\"(1)", RejectionCode.FunctionNotAllowed)]
    [InlineData("select \"pg_sleep\"(1)", RejectionCode.FunctionNotAllowed)]
    [InlineData("select pg_catalog /* x */ . /* y */ \"pg_sleep\" (1)", RejectionCode.FunctionNotAllowed)]
    [InlineData("select text(1)", RejectionCode.FunctionNotAllowed)]
    [InlineData("select regclass('loja.pedidos')", RejectionCode.FunctionNotAllowed)]
    [InlineData("select regclass 'loja.pedidos'", RejectionCode.UnsupportedConstruct)]
    [InlineData("select array['x']::regclass[]", RejectionCode.UnsupportedConstruct)]
    [InlineData("select * from (select 1) x, lateral (select * from clientes) y", RejectionCode.SchemaRequired)]
    [InlineData("select 1 where exists (with q as (select * from pg_user) select 1 from q)", RejectionCode.SchemaRequired)]
    [InlineData("with t as (select 1 union select * from t) select * from t", RejectionCode.SchemaRequired)]
    [InlineData("(with x as (select 1) select * from x) union select * from x", RejectionCode.SchemaRequired)]
    [InlineData("with recursive pg_user as (select * from pg_user) select 1", RejectionCode.UnsupportedConstruct)]
    [InlineData("with x as (select 1) select * from public.x", RejectionCode.ItemNotInStructure)]
    [InlineData("select * from U&\"pg\\005Fcatalog\".pg_class", RejectionCode.ItemNotInStructure)]
    public void Disguised_forms_are_refused(string statement, RejectionCode expected) =>
        ShouldReject(statement, expected);

    [Theory]
    [InlineData("select ", "- ", "1", "")]
    [InlineData("select ", "~ ", "1", "")]
    [InlineData("select 1", "", "", "::int")]
    [InlineData("select 1", "", "", " union select 1")]
    [InlineData("select 1", "", "", " || 'a'")]
    [InlineData("select 1", "", "", " is null")]
    [InlineData("select 1", "", "", " collate \"C\"")]
    [InlineData("select ", "abs(", "1", ")")]
    [InlineData("select ", "array[", "1", "]")]
    [InlineData("select ", "row(", "1", ")")]
    [InlineData("select ", "coalesce(", "1", ")")]
    [InlineData("select ", "(select ", "1", ")")]
    [InlineData("select ", "case when true then ", "1", " end")]
    [InlineData("select ", "exists (select ", "1", ")")]
    [InlineData("", "with a as (", "select 1", ") select 1")]
    [InlineData("select * from loja.pedidos a", "", "", " cross join loja.pedidos a")]
    [InlineData("select * from ", "(", "loja.pedidos a", " cross join loja.pedidos b)")]
    public async Task The_longest_possible_nesting_never_crashes(string head, string open, string core, string close)
    {
        foreach (var length in new[] { 500, 2_000, 8_000, 20_000 })
        {
            var times = (length - head.Length - core.Length) / (open.Length + close.Length);
            var statement = head + string.Concat(Enumerable.Repeat(open, times)) + core
                + string.Concat(Enumerable.Repeat(close, times));

            var result = await Task.Run(() => Validator.Validate(statement), TestContext.Current.CancellationToken);

            (result.Accepted is not null || !string.IsNullOrWhiteSpace(result.Rejection?.Message)).ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData("select x.pg_column_size from (select 1 as a) x")]
    [InlineData("select x.record_out from (select 1 as a) x")]
    [InlineData("with x as (select 1 as a) select x.hash_record from x")]
    [InlineData("select x.quote_nullable from (select 1 as a) x")]
    [InlineData("select x.pg_column_compression from (select nome from loja.clientes) x")]
    [InlineData("select c.pg_column_size, (select 1 from loja.pedidos c) from (select 1) c")]
    public void Functions_cannot_be_called_through_attribute_notation(string statement) =>
        ShouldReject(statement, RejectionCode.FunctionNotAllowed);

    [Fact]
    public void Deeply_nested_text_is_refused_without_crashing()
    {
        var parentheses = "select " + new string('(', 9000) + "1" + new string(')', 9000);
        var chain = "select " + string.Join(" + ", Enumerable.Repeat("1", 4900));
        var subqueries = "select * from " + string.Concat(Enumerable.Repeat("(select * from ", 600)) + "loja.clientes"
            + string.Concat(Enumerable.Repeat(") t", 600));
        var conditions = "select 1 where " + string.Concat(Enumerable.Repeat("not ", 4900)) + "true";

        foreach (var statement in new[] { parentheses, chain, subqueries, conditions })
        {
            var result = Validator.Validate(statement);

            if (result.Rejection is { } rejection)
            {
                rejection.Message.ShouldNotBeNullOrWhiteSpace();
            }
        }
    }
}
