using Microsoft.Extensions.Options;
using QueryAI.Infrastructure.Security.Settings;

namespace QueryAI.Api.Validations;

internal sealed class CredentialEncryptionSettingsValidator : IValidateOptions<CredentialEncryptionSettings>
{
    private const string Variable = "QUERYAI_ENCRYPTION_KEY";

    public ValidateOptionsResult Validate(string? name, CredentialEncryptionSettings options)
    {
        var failures = new List<string>();
        OptionsValidation.Require(failures, options.Key, Variable);
        if (failures.Count == 0 && !IsKeyWithExpectedSize(options.Key!))
        {
            failures.Add(
                $"A variável de ambiente {Variable} deve conter {CredentialEncryptionSettings.KeySizeInBytes} bytes em Base64 (gere com: openssl rand -base64 32).");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static bool IsKeyWithExpectedSize(string key)
    {
        var buffer = new byte[key.Length];
        return Convert.TryFromBase64String(key, buffer, out var written)
            && written == CredentialEncryptionSettings.KeySizeInBytes;
    }
}
