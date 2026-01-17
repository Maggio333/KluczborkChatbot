namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Buduje prompty systemowe z kontekstem RAG.
/// </summary>
public interface IPromptBuilder
{
    /// <summary>
    /// Buduje prompt do wykrywania tematu rozmowy (faza 0 orkiestracji).
    /// </summary>
    string BuildTopicDetectionPrompt(string userQuery);

    /// <summary>
    /// Buduje prompt do wykrywania numeru mapy (faza 1 orkiestracji).
    /// </summary>
    string BuildMapDetectionPrompt(string userQuery);

    /// <summary>
    /// Buduje system prompt z kontekstem RAG (faza 2 orkiestracji).
    /// </summary>
    string BuildSystemPrompt(string userQuery, int? mapNumber, string? topicId = null);
}
