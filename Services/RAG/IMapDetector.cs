namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Wykrywa numer mapy/piętra na podstawie zapytania użytkownika.
/// </summary>
public interface IMapDetector
{
    /// <summary>
    /// Analizuje zapytanie i zwraca numer mapy (0-5) lub null.
    /// </summary>
    int? DetectMapNumber(string userQuery);
}
