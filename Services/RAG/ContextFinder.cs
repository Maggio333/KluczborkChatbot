using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Wyszukuje relevantne fragmenty dokumentów - UPROSZCZONA WERSJA.
/// Dla pytań o lokalizacje zwraca TYLKO sekcję z rozmieszczenie.txt dla danego piętra.
/// </summary>
public sealed class ContextFinder : IContextFinder
{
    private readonly IReadOnlyDictionary<string, string> _documents;
    private readonly TopicMappingConfig _topicMapping;

    public ContextFinder(IDocumentLoader documentLoader, IConfigurationLoader configLoader)
    {
        _documents = documentLoader.LoadDocuments();
        _topicMapping = configLoader.LoadTopicMapping();
    }

    public string FindRelevantContext(string userQuery, int? mapNumber = null, string? topicId = null)
    {
        if (string.IsNullOrWhiteSpace(userQuery) || _documents.Count == 0)
        {
            return string.Empty;
        }

        var queryLower = userQuery.ToLowerInvariant();
        var isLocationQuery = queryLower.Contains("sala") || queryLower.Contains("gdzie") ||
                             queryLower.Contains("jak trafić") || queryLower.Contains("lokalizacja") ||
                             queryLower.Contains("piętro") || queryLower.Contains("parter");

        // Dla pytań o lokalizacje - TYLKO rozmieszczenie.txt, TYLKO sekcja danego piętra
        if (isLocationQuery && mapNumber.HasValue && _documents.TryGetValue("rozmieszczenie", out var rozmieszczenieContent))
        {
            var floorSection = ExtractFloorSection(rozmieszczenieContent, mapNumber.Value);
            if (!string.IsNullOrWhiteSpace(floorSection))
            {
                return floorSection;
            }
        }

        // Dla innych pytań - filtrujemy dokumenty na podstawie tematu (DRY - zamiast hardcodowania)
        var documentsToSearch = GetDocumentsForTopic(topicId);
        
        var relevantParts = new List<string>();
        foreach (var docName in documentsToSearch)
        {
            if (!_documents.TryGetValue(docName, out var content))
            {
                continue;
            }

            // Dla lokalizacji pomijamy rozmieszczenie (już obsłużone wyżej)
            if (docName == "rozmieszczenie" && isLocationQuery)
            {
                continue;
            }

            // UPROSZCZENIE: Dla dokumentów krótszych niż 1000 znaków - zwracamy cały dokument jeśli temat się zgadza
            if (content.Length < 1000 && !string.IsNullOrWhiteSpace(topicId))
            {
                relevantParts.Add(content.Trim());
                continue;
            }

            // Dla dłuższych dokumentów - zwracamy cały dokument (uproszczenie - nie wyszukujemy fragmentów)
            relevantParts.Add(content.Trim());
        }
        
        // Jeśli nie znaleźliśmy nic, ale mamy temat - zwróć cały dokument
        if (relevantParts.Count == 0 && !string.IsNullOrWhiteSpace(topicId))
        {
            var documentsForTopic = GetDocumentsForTopic(topicId);
            foreach (var docName in documentsForTopic)
            {
                if (_documents.TryGetValue(docName, out var content) && !string.IsNullOrWhiteSpace(content))
                {
                    relevantParts.Add(content.Trim());
                    break;
                }
            }
        }
        
        return string.Join("\n\n", relevantParts);
    }

    private HashSet<string> GetDocumentsForTopic(string? topicId)
    {
        // Jeśli nie mamy tematu, zwracamy wszystkie dokumenty (oprócz rozmieszczenie dla pytań nie o lokalizacje)
        if (string.IsNullOrWhiteSpace(topicId))
        {
            return _documents.Keys.Where(k => k != "rozmieszczenie").ToHashSet();
        }

        // Używamy konfiguracji do filtrowania dokumentów (DRY)
        var topic = _topicMapping.Topics.FirstOrDefault(t => t.Id == topicId);
        if (topic != null && topic.DocumentNames.Count > 0)
        {
            return topic.DocumentNames.ToHashSet();
        }

        // Fallback - zwracamy wszystkie dokumenty
        return _documents.Keys.ToHashSet();
    }

    private static string ExtractFloorSection(string content, int floorNumber)
    {
        var floorMarkers = floorNumber switch
        {
            0 => new[] { "PARTER", "mapa:0" },
            1 => new[] { "PIERWSZE PIĘTRO", "mapa:1" },
            2 => new[] { "DRUGIE PIĘTRO", "mapa:2" },
            3 => new[] { "TRZECIE PIĘTRO", "mapa:3" },
            4 => new[] { "CZWARTE PIĘTRO", "mapa:4" },
            5 => new[] { "PIĄTE PIĘTRO", "mapa:5" },
            _ => Array.Empty<string>()
        };

        if (floorMarkers.Length == 0)
        {
            return string.Empty;
        }

        var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.None);
        var result = new List<string>();
        var inSection = false;

        foreach (var line in lines)
        {
            var lineTrimmed = line.Trim();
            var lineUpper = lineTrimmed.ToUpperInvariant();

            // Początek sekcji naszego piętra
            if (floorMarkers.Any(marker => lineUpper.Contains(marker)))
            {
                inSection = true;
                result.Add(lineTrimmed);
                continue;
            }

            // Koniec sekcji - początek innej sekcji
            if (inSection)
            {
                if ((lineUpper.Contains("PIĘTRO") || lineUpper.Contains("PARTER")) &&
                    !floorMarkers.Any(marker => lineUpper.Contains(marker)))
                {
                    break;
                }

                if (lineUpper.Contains("OGÓLNE ZASADY"))
                {
                    break;
                }

                result.Add(lineTrimmed);
            }
        }

        return string.Join("\n", result);
    }
}
