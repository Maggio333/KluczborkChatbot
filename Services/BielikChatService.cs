using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using BielikWpfChatDemo.Config;
using BielikWpfChatDemo.Models;
using BielikWpfChatDemo.Services.RAG;

namespace BielikWpfChatDemo.Services;

/// <summary>
/// Prosty serwis rozmowy, który trzyma historię i wysyła ją do LM Studio przez REST API.
/// </summary>
public sealed class BielikChatService : IDisposable
{
    private static readonly HttpClient HttpClient = new();

    private readonly AppSettings _settings;
    private readonly IRagService _ragService;
    private readonly List<ChatMessage> _history = new();

    public BielikChatService(IRagService ragService)
    {
        _settings = AppSettings.Load();
        _ragService = ragService;
    }

    public IReadOnlyList<ChatMessage> History => _history.AsReadOnly();

    /// <summary>
    /// Wysyła wiadomość użytkownika do modelu i zwraca (success, topicId, mapNumber) dla debug info.
    /// </summary>
    public async Task<(bool Success, string? TopicId, int? MapNumber)> SendAsync(
        string userMessage,
        IProgress<string> tokenCallback,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            return (false, null, null);
        }

        // Dodaj wiadomość użytkownika do historii.
        _history.Add(new ChatMessage
        {
            Role = ChatRole.User,
            Content = userMessage
        });

        // Wstępnie dodaj pustą wiadomość asystenta, będziemy ją uzupełniać odpowiedzią z modelu.
        var assistantMessage = new ChatMessage
        {
            Role = ChatRole.Assistant,
            Content = string.Empty
        };
        _history.Add(assistantMessage);

        try
        {
            // Używamy prawdziwego streamingu z LM Studio API
            var fullResponse = new StringBuilder();
            var progressWrapper = new Progress<string>(chunk =>
            {
                fullResponse.Append(chunk);
                tokenCallback.Report(chunk);
            });
            
            var (success, topicId, mapNumber) = await CallModelStreamAsync(_history, progressWrapper, cancellationToken);
            
            // Aktualizujemy historię pełną odpowiedzią
            if (success && fullResponse.Length > 0)
            {
                assistantMessage.Content = fullResponse.ToString();
            }
            
            return (success, topicId, mapNumber);
        }
        catch (Exception ex)
        {
            assistantMessage.Content = $"[Błąd połączenia z modelem] {ex.Message}";
            tokenCallback.Report(assistantMessage.Content);
            return (false, null, null);
        }
    }

    /// <summary>
    /// Czyści historię rozmowy po stronie klienta (UI) i serwisu.
    /// </summary>
    public void Reset()
    {
        _history.Clear();
    }

    /// <summary>
    /// Prosty health-check: sprawdza, czy LM Studio odpowiada na endpoint /v1/models.
    /// </summary>
    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Próbujemy trafić w standardowy endpoint OpenAI /v1/models.
            var modelsUrl = _settings.ApiUrl;
            const string chatPath = "/chat/completions";
            if (modelsUrl.Contains(chatPath, StringComparison.OrdinalIgnoreCase))
            {
                modelsUrl = modelsUrl[..modelsUrl.IndexOf(chatPath, StringComparison.OrdinalIgnoreCase)] + "/models";
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, modelsUrl);
            using var response = await HttpClient.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Wywołuje model z prawdziwym streamingiem (Server-Sent Events).
    /// Zwraca (success, topicId, mapNumber) dla debug info.
    /// </summary>
    private async Task<(bool Success, string? TopicId, int? MapNumber)> CallModelStreamAsync(
        IEnumerable<ChatMessage> history,
        IProgress<string> progress,
        CancellationToken cancellationToken)
    {
        var messages = new List<LmStudioMessage>();

        // Budujemy system prompt: bazowy + RAG (jeśli włączony).
        string systemPrompt = _settings.MessagePrefix;
        string? detectedTopicId = null;
        int? detectedMapNumber = null;

        if (_settings.EnableRag)
        {
            var lastUserMessage = history.LastOrDefault(m => m.Role == ChatRole.User);
            if (lastUserMessage != null)
            {
                // FAZA 0: Orkiestracja - najpierw określamy temat rozmowy
                detectedTopicId = await DetectTopicAsync(lastUserMessage.Content, cancellationToken);
                
                // FAZA 1: Orkiestracja - jeśli temat to lokalizacja, określamy numer mapy
                if (detectedTopicId == "lokalizacja")
                {
                    detectedMapNumber = await DetectMapNumberAsync(lastUserMessage.Content, cancellationToken);
                    
                    // WZMOCNIENIE: Jeśli nie znaleźliśmy mapy, ale temat to lokalizacja - próbujemy jeszcze raz z heurystyką
                    if (!detectedMapNumber.HasValue)
                    {
                        detectedMapNumber = _ragService.DetectMapNumber(lastUserMessage.Content);
                    }
                    
                    // WZMOCNIENIE: Jeśli nadal nie ma mapy, ale pytanie brzmi jak lokalizacja - ustawiamy mapę 0 (parter) jako fallback
                    // Ale tylko jeśli pytanie zawiera słowa wskazujące na parter (sekretariat, recepcja, biblioteka, aula)
                    if (!detectedMapNumber.HasValue)
                    {
                        var queryLower = lastUserMessage.Content.ToLowerInvariant();
                        if (queryLower.Contains("sekretariat") || queryLower.Contains("recepcja") || 
                            queryLower.Contains("biblioteka") || queryLower.Contains("aula") ||
                            queryLower.Contains("parter") || queryLower.Contains("wejście") || queryLower.Contains("wejscie"))
                        {
                            detectedMapNumber = 0; // Parter jako fallback
                        }
                    }
                }
                
                // FAZA 2: Budujemy system prompt z informacją o temacie i mapie
                var ragPrompt = _ragService.BuildSystemPrompt(lastUserMessage.Content, detectedMapNumber, detectedTopicId);
                if (!string.IsNullOrWhiteSpace(ragPrompt))
                {
                    systemPrompt = ragPrompt;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(new LmStudioMessage { Role = "system", Content = systemPrompt });
        }

        foreach (var message in history)
        {
            messages.Add(new LmStudioMessage
            {
                Role = message.Role switch
                {
                    ChatRole.User => "user",
                    ChatRole.Assistant => "assistant",
                    ChatRole.System => "system",
                    _ => "user"
                },
                Content = message.Content
            });
        }

        var requestBody = new LmStudioRequest
        {
            Model = _settings.Model,
            Messages = messages,
            MaxTokens = _settings.MaxTokens,
            Temperature = _settings.Temperature,
            Stream = true // Włączamy streaming
        };

        var json = JsonSerializer.Serialize(requestBody);
        using var request = new HttpRequestMessage(HttpMethod.Post, _settings.ApiUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        // Ważne dla SSE
        request.Headers.Accept.Clear();
        request.Headers.Accept.ParseAdd("text/event-stream");

        using var response = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        string? line;
        bool hasContent = false;

        while ((line = await reader.ReadLineAsync()) != null && !cancellationToken.IsCancellationRequested)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (line.StartsWith(":")) continue; // Komentarze SSE
            if (!line.StartsWith("data: ")) continue;

            var payload = line["data: ".Length..].Trim();
            if (payload == "[DONE]") break;

            try
            {
                using var doc = JsonDocument.Parse(payload);
                var root = doc.RootElement;

                if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    var choice = choices[0];
                    if (choice.TryGetProperty("delta", out var delta))
                    {
                        if (delta.TryGetProperty("content", out var contentElement))
                        {
                            var content = contentElement.GetString();
                            if (!string.IsNullOrEmpty(content))
                            {
                                hasContent = true;
                                progress.Report(content);
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Ignoruj nieprawidłowe JSON (może być keep-alive)
                continue;
            }
        }

        return (hasContent, detectedTopicId, detectedMapNumber);
    }

    /// <summary>
    /// FAZA 0 ORKIESTRACJI: Wykrywa temat rozmowy poprzez zapytanie do modelu lub heurystykę.
    /// </summary>
    private async Task<string?> DetectTopicAsync(string userQuery, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userQuery)) return null;

        // Najpierw próbujemy heurystykę (szybsze)
        var heuristicTopic = _ragService.DetectTopic(userQuery);
        if (!string.IsNullOrWhiteSpace(heuristicTopic))
        {
            return heuristicTopic;
        }

        // Jeśli heurystyka nie zadziałała, pytamy model (LM Studio)
        try
        {
            var topicDetectionPrompt = _ragService.BuildTopicDetectionPrompt(userQuery);
            var detectionMessages = new List<LmStudioMessage>
            {
                new() { Role = "system", Content = topicDetectionPrompt },
                new() { Role = "user", Content = userQuery }
            };
            var requestBody = new LmStudioRequest 
            { 
                Model = _settings.Model, 
                Messages = detectionMessages, 
                MaxTokens = 10, 
                Temperature = 0.1f, 
                Stream = false 
            };
            var json = JsonSerializer.Serialize(requestBody);
            using var request = new HttpRequestMessage(HttpMethod.Post, _settings.ApiUrl) 
            { 
                Content = new StringContent(json, Encoding.UTF8, "application/json") 
            };
            using var response = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var result = await JsonSerializer.DeserializeAsync<LmStudioResponse>(stream, cancellationToken: cancellationToken);

            if (result?.Choices is { Count: > 0 })
            {
                var content = result.Choices[0].Message.Content ?? string.Empty;
                var match = Regex.Match(content, @"<temat:(\w+)>");
                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }
        }
        catch
        {
            // Log error, return default
        }
        return null;
    }

    /// <summary>
    /// FAZA 1 ORKIESTRACJI: Wykrywa numer mapy poprzez zapytanie do modelu.
    /// </summary>
    private async Task<int?> DetectMapNumberAsync(string userQuery, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userQuery))
        {
            return null;
        }

        // Najpierw próbujemy prostą heurystykę (szybsze)
        var heuristicMap = _ragService.DetectMapNumber(userQuery);
        if (heuristicMap.HasValue)
        {
            return heuristicMap;
        }

        // Jeśli heurystyka nie zadziałała, pytamy model
        try
        {
            var mapDetectionPrompt = _ragService.BuildMapDetectionPrompt(userQuery);
            
            var detectionMessages = new List<LmStudioMessage>
            {
                new() { Role = "system", Content = mapDetectionPrompt },
                new() { Role = "user", Content = userQuery }
            };

            var requestBody = new LmStudioRequest
            {
                Model = _settings.Model,
                Messages = detectionMessages,
                MaxTokens = 10, // Tylko numer mapy
                Temperature = 0.1f, // Niska temperatura dla deterministycznej odpowiedzi
                Stream = false
            };

            var json = JsonSerializer.Serialize(requestBody);
            using var request = new HttpRequestMessage(HttpMethod.Post, _settings.ApiUrl)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            using var response = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var result = await JsonSerializer.DeserializeAsync<LmStudioResponse>(stream, cancellationToken: cancellationToken);

            if (result?.Choices is { Count: > 0 })
            {
                var content = result.Choices[0].Message.Content ?? string.Empty;
                
                // Parsujemy odpowiedź typu "<mapa:3>" lub "3"
                if (content.Contains("<mapa:null>", StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                var match = Regex.Match(content, @"<mapa:(\d+)>");
                if (match.Success && int.TryParse(match.Groups[1].Value, out var mapNum))
                {
                    return mapNum;
                }

                // Fallback: próbujemy wyciągnąć samą liczbę
                if (int.TryParse(content.Trim(), out var num) && num >= 0 && num <= 5)
                {
                    return num;
                }
            }
        }
        catch
        {
            // W przypadku błędu, wracamy do heurystyki lub null
        }

        return null;
    }

    public void Dispose()
    {
        // HttpClient jest współdzielony i nie powinien być tutaj utylizowany.
    }
}

internal sealed class LmStudioRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("messages")]
    public List<LmStudioMessage> Messages { get; set; } = new();

    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; set; }

    [JsonPropertyName("temperature")]
    public float Temperature { get; set; }

    [JsonPropertyName("stream")]
    public bool Stream { get; set; }
}

internal sealed class LmStudioMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = "user";

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;
}

internal sealed class LmStudioResponse
{
    [JsonPropertyName("choices")]
    public List<LmStudioChoice> Choices { get; set; } = new();
}

internal sealed class LmStudioChoice
{
    [JsonPropertyName("message")]
    public LmStudioMessage Message { get; set; } = new();
}
