using QueryAI.Domain.Structures.Enums;

namespace QueryAI.Application.Structures.Dtos;

public sealed record StructureRefreshResultDto(StructureReadStatus Status, StructureSummaryDto? Summary);
