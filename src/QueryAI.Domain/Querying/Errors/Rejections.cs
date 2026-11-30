using QueryAI.Domain.Querying.Enums;
using QueryAI.Domain.Querying.Models;

namespace QueryAI.Domain.Querying.Errors;

public static class Rejections
{
    public static Rejection InvalidSyntax(string detail) =>
        new(RejectionCode.InvalidSyntax, $"O SQL não pôde ser analisado: {detail}");

    public static Rejection EmptyStatement() =>
        new(RejectionCode.InvalidSyntax, "Escreva uma consulta SELECT.");

    public static Rejection TooComplex() =>
        new(RejectionCode.UnsupportedConstruct, "A consulta é complexa demais para ser analisada. Simplifique-a.");

    public static Rejection MultipleStatements() =>
        new(RejectionCode.MultipleStatements, "Envie apenas um comando por vez.");

    public static Rejection NotReadOnly() =>
        new(RejectionCode.NotReadOnly, "Somente consultas de leitura (SELECT) são permitidas.");

    public static Rejection Unsupported(string construct) =>
        new(RejectionCode.UnsupportedConstruct, $"{construct} não é permitido.", construct);

    public static Rejection FunctionNotAllowed(string function) =>
        new(RejectionCode.FunctionNotAllowed, $"A função {function} não está na lista de funções permitidas.", function);

    public static Rejection SchemaRequired(string table) =>
        new(RejectionCode.SchemaRequired, $"Informe o schema da tabela {table}, no formato schema.tabela.", table);

    public static Rejection ItemNotInStructure(string item) =>
        new(RejectionCode.ItemNotInStructure, $"{item} não está na estrutura lida desta conexão.", item);

    public static Rejection ObjectBlocked(string item) =>
        new(RejectionCode.ItemBlocked, $"{item} está bloqueada para consultas.", item);

    public static Rejection ColumnBlocked(string item) =>
        new(
            RejectionCode.ItemBlocked,
            $"A coluna {item} está bloqueada. Liste apenas colunas liberadas e, se outra tabela tiver uma coluna com o mesmo nome, qualifique-a com o apelido.",
            item);

    public static Rejection StructureNeverRead() =>
        new(RejectionCode.StructureNeverRead, "A estrutura desta conexão ainda não foi lida.");

    public static Rejection StructureOutdated() =>
        new(RejectionCode.StructureOutdated, "A estrutura está desatualizada. Atualize-a antes de consultar.");

    public static Rejection StructureChanged(string item) =>
        new(RejectionCode.StructureChanged, $"{item} mudou no banco desde a última leitura. Atualize a estrutura.", item);

    public static Rejection UserCanWrite(string permission) =>
        new(
            RejectionCode.UserCanWrite,
            "O usuário desta conexão pode alterar o banco. Use um usuário com permissão somente de leitura.",
            permission);

    public static Rejection InternalTable(string item) =>
        new(RejectionCode.InternalTable, $"{item} é uma tabela interna do QueryAI e não pode ser consultada.", item);
}
