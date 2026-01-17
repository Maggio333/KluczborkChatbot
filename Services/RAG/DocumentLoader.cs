using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Ładuje dokumenty tekstowe z folderu Documents.
/// </summary>
public sealed class DocumentLoader : IDocumentLoader
{
    public IReadOnlyDictionary<string, string> LoadDocuments()
    {
        var documents = new Dictionary<string, string>();
        var baseDir = AppContext.BaseDirectory;
        var documentsPath = Path.Combine(baseDir, "Documents");

        if (!Directory.Exists(documentsPath))
        {
            Directory.CreateDirectory(documentsPath);
            return documents;
        }

        foreach (var file in Directory.GetFiles(documentsPath, "*.txt", SearchOption.TopDirectoryOnly))
        {
            var fileName = Path.GetFileNameWithoutExtension(file);
            var content = File.ReadAllText(file, Encoding.UTF8);
            documents[fileName] = content;
        }

        return documents;
    }
}
