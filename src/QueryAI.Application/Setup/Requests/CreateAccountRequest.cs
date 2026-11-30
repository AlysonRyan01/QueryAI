namespace QueryAI.Application.Setup.Requests;

public sealed record CreateAccountRequest(string Name, string Email, string Password, string PasswordConfirmation);
