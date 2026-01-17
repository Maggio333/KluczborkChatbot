using System.Linq;
using System.Text.RegularExpressions;

namespace BielikWpfChatDemo.Services.RAG;

/// <summary>
/// Wykrywa numer mapy/piętra na podstawie zapytania użytkownika (używa konfiguracji z JSON - DRY).
/// </summary>
public sealed class MapDetector : IMapDetector
{
    private readonly IReadOnlyDictionary<string, string> _documents;
    private readonly FloorMappingConfig _mapping;

    public MapDetector(IDocumentLoader documentLoader, IConfigurationLoader configLoader)
    {
        _documents = documentLoader.LoadDocuments();
        _mapping = configLoader.LoadFloorMapping();
    }

    public int? DetectMapNumber(string userQuery)
    {
        if (string.IsNullOrWhiteSpace(userQuery))
        {
            return null;
        }

        var queryLower = userQuery.ToLowerInvariant();

        // 1. Najpierw próbujemy wyciągnąć numer sali (np. "sala 401" → 4)
        var roomFloor = ExtractRoomNumberFromQuery(userQuery);
        if (roomFloor.HasValue)
        {
            return roomFloor.Value;
        }

        // 2. Sprawdzamy kierunki z konfiguracji (DRY - zamiast hardcodowania)
        foreach (var (course, floor) in _mapping.CourseToFloor)
        {
            if (queryLower.Contains(course))
            {
                return floor;
            }
        }

        // 3. Sprawdzamy wzorce pięter z konfiguracji (DRY)
        foreach (var (floorKey, patterns) in _mapping.FloorPatterns)
        {
            if (patterns.Any(p => queryLower.Contains(p)))
            {
                if (int.TryParse(floorKey, out var floorNum))
                {
                    return floorNum;
                }
            }
        }

        return null;
    }

    private int? ExtractRoomNumberFromQuery(string userQuery)
    {
        var match = Regex.Match(userQuery, @"(?:sala|sali|sale|salę|salą)\s*(\d{3})|(\d{3})", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            var roomNumStr = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
            if (int.TryParse(roomNumStr, out var roomNum) && 
                roomNum >= _mapping.RoomNumberRange.Min && 
                roomNum <= _mapping.RoomNumberRange.Max)
            {
                return roomNum / 100; // Pierwsza cyfra = piętro
            }
        }
        return null;
    }
}
