using System.Text.Json.Serialization;

namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Modele konfiguracyjne dla RAG (DRY - wszystkie stringi w plikach JSON).
/// </summary>
public sealed class PromptsConfig
{
    [JsonPropertyName("topicDetection")]
    public TopicDetectionConfig TopicDetection { get; set; } = new();

    [JsonPropertyName("mapDetection")]
    public MapDetectionConfig MapDetection { get; set; } = new();

    [JsonPropertyName("systemPrompt")]
    public SystemPromptConfig SystemPrompt { get; set; } = new();
}

public sealed class TopicDetectionConfig
{
    [JsonPropertyName("systemRole")]
    public string SystemRole { get; set; } = string.Empty;

    [JsonPropertyName("task")]
    public string Task { get; set; } = string.Empty;

    [JsonPropertyName("instruction")]
    public string Instruction { get; set; } = string.Empty;
}

public sealed class MapDetectionConfig
{
    [JsonPropertyName("systemRole")]
    public string SystemRole { get; set; } = string.Empty;

    [JsonPropertyName("task")]
    public string Task { get; set; } = string.Empty;

    [JsonPropertyName("instruction")]
    public string Instruction { get; set; } = string.Empty;
}

public sealed class SystemPromptConfig
{
    [JsonPropertyName("baseRole")]
    public string BaseRole { get; set; } = string.Empty;

    [JsonPropertyName("criticalRule")]
    public string CriticalRule { get; set; } = string.Empty;

    [JsonPropertyName("noContextMessage")]
    public string NoContextMessage { get; set; } = string.Empty;

    [JsonPropertyName("formatInstructions")]
    public FormatInstructionsConfig FormatInstructions { get; set; } = new();
}

public sealed class FormatInstructionsConfig
{
    [JsonPropertyName("withMap")]
    public string WithMap { get; set; } = string.Empty;

    [JsonPropertyName("floorRestriction")]
    public string FloorRestriction { get; set; } = string.Empty;
}

public sealed class FloorMappingConfig
{
    [JsonPropertyName("courseToFloor")]
    public Dictionary<string, int> CourseToFloor { get; set; } = new();

    [JsonPropertyName("floorPatterns")]
    public Dictionary<string, List<string>> FloorPatterns { get; set; } = new();

    [JsonPropertyName("roomNumberRange")]
    public RoomNumberRangeConfig RoomNumberRange { get; set; } = new();
}

public sealed class RoomNumberRangeConfig
{
    [JsonPropertyName("min")]
    public int Min { get; set; } = 100;

    [JsonPropertyName("max")]
    public int Max { get; set; } = 599;
}

public sealed class FloorNamesConfig
{
    [JsonPropertyName("floorNames")]
    public Dictionary<string, string> FloorNames { get; set; } = new();

    [JsonPropertyName("defaultFloorName")]
    public string DefaultFloorName { get; set; } = "szkole";
}

public sealed class MapDescriptionsConfig
{
    [JsonPropertyName("maps")]
    public List<MapDescription> Maps { get; set; } = new();
}

public sealed class MapDescription
{
    [JsonPropertyName("number")]
    public int Number { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
}

public sealed class TopicMappingConfig
{
    [JsonPropertyName("topics")]
    public List<TopicConfig> Topics { get; set; } = new();

    [JsonPropertyName("defaultTopic")]
    public string DefaultTopic { get; set; } = "informacje";
}

public sealed class TopicConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("keywords")]
    public List<string> Keywords { get; set; } = new();

    [JsonPropertyName("documentNames")]
    public List<string> DocumentNames { get; set; } = new();
}
