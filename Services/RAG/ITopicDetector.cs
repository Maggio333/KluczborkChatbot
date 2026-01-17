namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Wykrywa temat rozmowy na podstawie zapytania użytkownika.
/// </summary>
public interface ITopicDetector
{
    /// <summary>
    /// Analizuje zapytanie i zwraca identyfikator tematu (np. "regulamin", "kierunki", "lokalizacja").
    /// </summary>
    string? DetectTopic(string userQuery);
}
