using System.IO;
using System.Text.Json;
using BielikWpfChatDemo.Services.RAG;

namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Ładuje konfigurację z plików JSON (SRP - tylko ładowanie konfiguracji).
/// </summary>
public sealed class ConfigurationLoader : IConfigurationLoader
{
    private readonly string _configPath;

    public ConfigurationLoader()
    {
        _configPath = Path.Combine(AppContext.BaseDirectory, "Config");
    }

    public PromptsConfig LoadPrompts()
    {
        var filePath = Path.Combine(_configPath, "prompts.json");
        return LoadJson<PromptsConfig>(filePath);
    }

    public FloorMappingConfig LoadFloorMapping()
    {
        var filePath = Path.Combine(_configPath, "floor-mapping.json");
        return LoadJson<FloorMappingConfig>(filePath);
    }

    public FloorNamesConfig LoadFloorNames()
    {
        var filePath = Path.Combine(_configPath, "floor-names.json");
        return LoadJson<FloorNamesConfig>(filePath);
    }

    public MapDescriptionsConfig LoadMapDescriptions()
    {
        var filePath = Path.Combine(_configPath, "map-descriptions.json");
        return LoadJson<MapDescriptionsConfig>(filePath);
    }

    public TopicMappingConfig LoadTopicMapping()
    {
        var filePath = Path.Combine(_configPath, "topic-mapping.json");
        return LoadJson<TopicMappingConfig>(filePath);
    }

    /// <summary>
    /// Waliduje konfigurację przy starcie - sprawdza czy wszystkie wymagane pliki istnieją.
    /// </summary>
    public List<string> ValidateConfiguration()
    {
        var errors = new List<string>();
        var requiredFiles = new[]
        {
            "prompts.json",
            "floor-mapping.json",
            "floor-names.json",
            "map-descriptions.json",
            "topic-mapping.json"
        };

        foreach (var fileName in requiredFiles)
        {
            var filePath = Path.Combine(_configPath, fileName);
            if (!File.Exists(filePath))
            {
                errors.Add($"Brakuje pliku konfiguracyjnego: {fileName}");
            }
        }

        // Sprawdź czy topic-mapping.json ma poprawne dane
        try
        {
            var topicMapping = LoadTopicMapping();
            if (topicMapping.Topics.Count == 0)
            {
                errors.Add("topic-mapping.json nie zawiera żadnych tematów");
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Błąd parsowania topic-mapping.json: {ex.Message}");
        }

        return errors;
    }

    private static T LoadJson<T>(string filePath) where T : new()
    {
        if (!File.Exists(filePath))
        {
            return new T();
        }

        try
        {
            var json = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
            return JsonSerializer.Deserialize<T>(json) ?? new T();
        }
        catch
        {
            return new T();
        }
    }
}
