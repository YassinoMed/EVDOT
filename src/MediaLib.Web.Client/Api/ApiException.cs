using System.Net;
using System.Text.Json;

namespace MediaLib.Web.Client.Api;

/// <summary>
/// Erreur applicative normalisée à partir d'une réponse ProblemDetails du BFF.
/// </summary>
public sealed class ApiException : Exception
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ApiException(
        HttpStatusCode statusCode,
        string title,
        string? detail,
        IReadOnlyDictionary<string, string[]> errors,
        string? code = null)
        : base(string.IsNullOrWhiteSpace(detail) ? title : $"{title} : {detail}")
    {
        StatusCode = statusCode;
        Title = title;
        Detail = detail;
        Errors = errors;
        Code = code;
    }

    public HttpStatusCode StatusCode { get; }

    public string Title { get; }

    public string? Detail { get; }

    public string? Code { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;

    public static async Task<ApiException> FromResponseAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        return FromPayload((int)response.StatusCode, payload);
    }

    public static ApiException FromPayload(int statusCode, string? payload)
    {
        var title = "La requête n'a pas pu être traitée.";
        string? detail = null;
        string? code = null;
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(payload))
        {
            try
            {
                using var document = JsonDocument.Parse(payload);
                var root = document.RootElement;

                if (root.TryGetProperty("title", out var titleElement)
                    && titleElement.ValueKind == JsonValueKind.String)
                {
                    title = titleElement.GetString() ?? title;
                }

                if (root.TryGetProperty("detail", out var detailElement)
                    && detailElement.ValueKind == JsonValueKind.String)
                {
                    detail = detailElement.GetString();
                }

                if (root.TryGetProperty("code", out var codeElement)
                    && codeElement.ValueKind == JsonValueKind.String)
                {
                    code = codeElement.GetString();
                }

                if (root.TryGetProperty("errors", out var errorsElement)
                    && errorsElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var property in errorsElement.EnumerateObject())
                    {
                        var messages = property.Value.ValueKind == JsonValueKind.Array
                            ? property.Value.EnumerateArray()
                                .Where(item => item.ValueKind == JsonValueKind.String)
                                .Select(item => item.GetString())
                                .Where(message => !string.IsNullOrWhiteSpace(message))
                                .Cast<string>()
                                .ToArray()
                            : [];

                        if (messages.Length > 0)
                        {
                            errors[property.Name] = messages;
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Une réponse non JSON reste une erreur HTTP exploitable, sans exposer son corps brut.
            }
        }

        return new ApiException((HttpStatusCode)statusCode, title, detail, errors, code);
    }
}
