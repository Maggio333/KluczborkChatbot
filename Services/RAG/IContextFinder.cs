namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Wyszukuje relevantne fragmenty dokumentów na podstawie zapytania.
/// </summary>
public interface IContextFinder
{
    /// <summary>
    /// Zwraca tylko fragmenty dotyczące danego piętra (jeśli mapNumber != null) i tematu (jeśli topicId != null).
    /// </summary>
    string FindRelevantContext(string userQuery, int? mapNumber = null, string? topicId = null);
}
