using System.Text;
using System.Text.Json;

namespace DAKOptimizer.Diagnostics;

/// <summary>Cliente opcional para diagnóstico assistido. Nunca aplica alterações no Windows.</summary>
public sealed class GeminiDiagnosticClient
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _endpoint;
    private readonly string _model;

    public GeminiDiagnosticClient(HttpClient? http = null, string? apiKey = null, string? endpoint = null, string? model = null)
    {
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
        _apiKey = apiKey ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;
        _endpoint = endpoint ?? Environment.GetEnvironmentVariable("DAK_GEMINI_ENDPOINT")
            ?? "https://generativelanguage.googleapis.com/v1beta/interactions";
        _model = model ?? Environment.GetEnvironmentVariable("DAK_GEMINI_MODEL") ?? "gemini-4-hydrogen";
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    public async Task<string> AnalyzeAsync(string diagnostic, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured) throw new InvalidOperationException("Configure GEMINI_API_KEY no ambiente do usuário antes de usar a análise por IA.");
        var prompt = "Você é o assistente técnico do DAK Optimizer. Analise o diagnóstico abaixo em português brasileiro. " +
                     "Separe fatos observados, riscos, ações seguras e ações que não devem ser executadas automaticamente. " +
                     "Não invente métricas, não prometa FPS e não recomende desativar segurança.\n\n" + diagnostic;
        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint);
        request.Headers.Add("x-goog-api-key", _apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(new { model = _model, store = false, input = prompt, generation_config = new { thinking_level = "low" } }), Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Gemini retornou {(int)response.StatusCode}: {body}");
        using var json = JsonDocument.Parse(body);
        if (json.RootElement.TryGetProperty("output_text", out var direct)) return direct.GetString() ?? "Resposta vazia.";
        if (json.RootElement.TryGetProperty("steps", out var steps))
            foreach (var step in steps.EnumerateArray())
                if (step.TryGetProperty("type", out var type) && type.GetString() == "model_output" && step.TryGetProperty("content", out var content))
                    foreach (var part in content.EnumerateArray())
                        if (part.TryGetProperty("text", out var text)) return text.GetString() ?? "Resposta vazia.";
        return "A API respondeu, mas não retornou texto de análise.";
    }
}
