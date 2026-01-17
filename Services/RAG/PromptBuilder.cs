using System.Text;

namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Buduje prompty systemowe z kontekstem RAG (używa konfiguracji z JSON - DRY).
/// </summary>
public sealed class PromptBuilder : IPromptBuilder
{
    private readonly IContextFinder _contextFinder;
    private readonly IConfigurationLoader _configLoader;
    private readonly PromptsConfig _prompts;
    private readonly FloorNamesConfig _floorNames;
    private readonly MapDescriptionsConfig _mapDescriptions;
    private readonly TopicMappingConfig _topicMapping;

    public PromptBuilder(IContextFinder contextFinder, IConfigurationLoader configLoader)
    {
        _contextFinder = contextFinder;
        _configLoader = configLoader;
        _prompts = configLoader.LoadPrompts();
        _floorNames = configLoader.LoadFloorNames();
        _mapDescriptions = configLoader.LoadMapDescriptions();
        _topicMapping = configLoader.LoadTopicMapping();
    }

    public string BuildTopicDetectionPrompt(string userQuery)
    {
        var config = _prompts.TopicDetection;

        var sb = new StringBuilder();
        sb.AppendLine(config.SystemRole);
        sb.AppendLine(config.Task);
        sb.AppendLine("\nDOSTĘPNE TEMATY:");

        // Używamy konfiguracji z topic-mapping.json (DRY)
        foreach (var topic in _topicMapping.Topics)
        {
            sb.AppendLine($"- <temat:{topic.Id}> - {topic.Name}");
        }

        sb.AppendLine("\nINSTRUKCJA:");
        sb.AppendLine(config.Instruction);

        return sb.ToString();
    }

    public string BuildMapDetectionPrompt(string userQuery)
    {
        var context = _contextFinder.FindRelevantContext(userQuery, null);
        var config = _prompts.MapDetection;

        var sb = new StringBuilder();
        sb.AppendLine(config.SystemRole);
        sb.AppendLine(config.Task);
        sb.AppendLine("\nDOSTĘPNE MAPY:");

        // Używamy konfiguracji z map-descriptions.json (DRY)
        foreach (var map in _mapDescriptions.Maps)
        {
            sb.AppendLine($"- <mapa:{map.Number}> - {map.Description}");
        }

        if (!string.IsNullOrWhiteSpace(context))
        {
            sb.AppendLine("\nKONTEKST Z DOKUMENTÓW:");
            sb.AppendLine(context);
        }

        sb.AppendLine("\nINSTRUKCJA:");
        sb.AppendLine(config.Instruction);

        return sb.ToString();
    }

    public string BuildSystemPrompt(string userQuery, int? mapNumber, string? topicId = null)
    {
        var context = _contextFinder.FindRelevantContext(userQuery, mapNumber, topicId);
        var floorName = GetFloorName(mapNumber);
        var config = _prompts.SystemPrompt;

        var sb = new StringBuilder();
        sb.AppendLine(config.BaseRole);
        sb.AppendLine("\n═══════════════════════════════════════════════════════════════");
        sb.AppendLine(config.CriticalRule);
        sb.AppendLine("═══════════════════════════════════════════════════════════════");

        if (!string.IsNullOrWhiteSpace(context))
        {
            sb.AppendLine("\nINFORMACJE Z DOKUMENTÓW SZKOŁY (TYLKO TE MOŻESZ UŻYWAĆ):");
            sb.AppendLine("───────────────────────────────────────────────────────────");
            sb.AppendLine(context);
            sb.AppendLine("───────────────────────────────────────────────────────────");

            if (mapNumber.HasValue)
            {
                // Używamy konfiguracji zamiast hardcodowanych stringów (DRY)
                var restriction = config.FormatInstructions.FloorRestriction
                    .Replace("{floorName}", floorName)
                    .Replace("{mapNumber}", mapNumber.Value.ToString());
                sb.AppendLine($"\n{restriction}");
            }
        }
        else
        {
            sb.AppendLine($"\nUWAGA: {config.NoContextMessage}");
        }

        // WZMOCNIENIE: Dla pytań o lokalizacje zawsze wymuszamy mapę
        if (topicId == "lokalizacja")
        {
            // Jeśli mamy mapę - użyj jej
            if (mapNumber.HasValue)
            {
                var format = config.FormatInstructions.WithMap
                    .Replace("{mapNumber}", mapNumber.Value.ToString())
                    .Replace("{floorName}", floorName);
                sb.AppendLine($"\n{format}");
            }
            else
            {
                // Jeśli nie mamy mapy, ale temat to lokalizacja - wymuszamy mapę 0 (parter) jako fallback
                sb.AppendLine("\n⚠️ WAŻNE: To pytanie dotyczy lokalizacji!");
                sb.AppendLine("ZAWSZE na początku odpowiedzi umieść tag <mapa:N> z odpowiednim numerem mapy!");
                sb.AppendLine("Jeśli nie jesteś pewien, użyj <mapa:0> dla parteru.");
            }
        }
        else if (mapNumber.HasValue)
        {
            // Dla innych tematów, jeśli mamy mapę - użyj jej
            var format = config.FormatInstructions.WithMap
                .Replace("{mapNumber}", mapNumber.Value.ToString())
                .Replace("{floorName}", floorName);
            sb.AppendLine($"\n{format}");
        }

        return sb.ToString();
    }

    private string GetFloorName(int? floorNumber)
    {
        if (!floorNumber.HasValue)
        {
            return _floorNames.DefaultFloorName;
        }

        var key = floorNumber.Value.ToString();
        return _floorNames.FloorNames.TryGetValue(key, out var name) 
            ? name 
            : _floorNames.DefaultFloorName;
    }
}
