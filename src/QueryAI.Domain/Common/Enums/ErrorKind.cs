namespace QueryAI.Domain.Common.Enums;

public enum ErrorKind
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Locked,
    Unprocessable,
    BadGateway,
}
