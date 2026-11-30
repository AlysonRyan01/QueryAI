using Microsoft.Extensions.Options;
using QueryAI.Api.Options;
using QueryAI.Infrastructure.Ai.Settings;

namespace QueryAI.Api.Validations;

internal sealed class OpenRouterSettingsValidator(IOptions<SecurityOptions> security)
    : IValidateOptions<OpenRouterSettings>
{
    public ValidateOptionsResult Validate(string? name, OpenRouterSettings options)
    {
        var valid = Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var address)
            && (address.Scheme == Uri.UriSchemeHttps
                || (address.Scheme == Uri.UriSchemeHttp && security.Value.AllowInsecureHttp))
            && address.UserInfo.Length == 0;

        return valid
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                "A variável de ambiente QUERYAI_OPENROUTER_BASE_URL deve ser um endereço HTTPS.");
    }
}
