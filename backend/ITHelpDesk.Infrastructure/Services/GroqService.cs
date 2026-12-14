using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ITHelpDesk.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class GroqService : IGroqService
{
    private readonly IHttpClientFactory httpClientFactory;
    private readonly IConfiguration config;
    private readonly ILogger<GroqService> log;

    public GroqService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<GroqService> logger)
    {
        this.httpClientFactory = httpClientFactory;
        config = configuration;
        log = logger;
    }

    public async Task<JsonElement?> CompleteJsonAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct = default)
    {
        var apiKey = config["Ai:ApiKey"];
        var endpoint = config["Ai:Endpoint"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(endpoint))
        {
            return null;
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(12));

        var payload = new
        {
            model = config["Ai:Model"] ?? "openai/gpt-oss-20b",
            temperature = 0.2,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var client = httpClientFactory.CreateClient("AiClassifier");
        using var response = await client.SendAsync(request, timeoutCts.Token);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            log.LogWarning(
                "Groq request failed with status {StatusCode}: {Error}",
                response.StatusCode,
                error[..Math.Min(error.Length, 500)]);
            return null;
        }

        var json = await response.Content.ReadAsStringAsync(timeoutCts.Token);
        using var document = JsonDocument.Parse(json);
        var content = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        using var parsed = JsonDocument.Parse(content);
        return parsed.RootElement.Clone();
    }
}
