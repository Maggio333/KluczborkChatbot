namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Ładuje dokumenty tekstowe z folderu Documents.
/// </summary>
public interface IDocumentLoader
{
    /// <summary>
    /// Zwraca słownik: nazwa pliku (bez rozszerzenia) → zawartość.
    /// </summary>
    IReadOnlyDictionary<string, string> LoadDocuments();
}
