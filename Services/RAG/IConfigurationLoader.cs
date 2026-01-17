using System.Collections.Generic;

namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Ładuje konfigurację z plików JSON (prompty, mapowania, nazwy pięter).
/// </summary>
public interface IConfigurationLoader
{
    /// <summary>
    /// Ładuje konfigurację promptów z prompts.json.
    /// </summary>
    PromptsConfig LoadPrompts();

    /// <summary>
    /// Ładuje mapowanie kierunków i wzorców pięter z floor-mapping.json.
    /// </summary>
    FloorMappingConfig LoadFloorMapping();

    /// <summary>
    /// Ładuje nazwy pięter z floor-names.json.
    /// </summary>
    FloorNamesConfig LoadFloorNames();

    /// <summary>
    /// Ładuje opisy map z map-descriptions.json.
    /// </summary>
    MapDescriptionsConfig LoadMapDescriptions();

    /// <summary>
    /// Ładuje mapowanie tematów z topic-mapping.json.
    /// </summary>
    TopicMappingConfig LoadTopicMapping();

    /// <summary>
    /// Waliduje konfigurację - sprawdza czy wszystkie wymagane pliki istnieją.
    /// </summary>
    List<string> ValidateConfiguration();
}
