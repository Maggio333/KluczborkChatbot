using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace BielikWpfChatDemo.Models;

public enum ChatRole
{
    System,
    User,
    Assistant
}

/// <summary>
/// Pojedyncza wiadomość na czacie (z powiadamianiem o zmianach dla WPF).
/// </summary>
public sealed class ChatMessage : INotifyPropertyChanged
{
    private ChatRole _role;
    private string _content = string.Empty;
    private BitmapImage? _mapImage;

    public ChatRole Role
    {
        get => _role;
        set => SetField(ref _role, value);
    }

    public string Content
    {
        get => _content;
        set
        {
            if (SetField(ref _content, value))
            {
                // Automatycznie wykrywamy i parsujemy <mapa:N> w treści
                // Ładujemy obrazek tylko jeśli jeszcze go nie mamy (podczas streamingu)
                if (_mapImage == null)
                {
                    var newImage = ExtractMapImage(value);
                    if (newImage != null)
                    {
                        MapImage = newImage;
                    }
                }
                // Powiadamiamy o zmianie DisplayContent, bo zależy od Content
                OnPropertyChanged(nameof(DisplayContent));
            }
        }
    }

    /// <summary>
    /// Obrazek mapy, jeśli wiadomość zawiera <mapa:N>.
    /// </summary>
    public BitmapImage? MapImage
    {
        get => _mapImage;
        set => SetField(ref _mapImage, value);
    }

    /// <summary>
    /// Treść wiadomości bez tagu <mapa:N> (do wyświetlenia).
    /// </summary>
    public string DisplayContent
    {
        get
        {
            if (string.IsNullOrWhiteSpace(_content))
            {
                return string.Empty;
            }

            // Usuwamy tag <mapa:N> z treści, żeby nie wyświetlać go jako tekst
            return Regex.Replace(
                _content,
                @"<mapa:\d+>",
                string.Empty,
                RegexOptions.IgnoreCase).Trim();
        }
    }

    /// <summary>
    /// Wyciąga obrazek mapy z treści wiadomości (np. <mapa:4> → Images/mapa4.png).
    /// Zwraca BitmapImage dla WPF Image.Source.
    /// </summary>
    private static BitmapImage? ExtractMapImage(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        // WAŻNE: Szukamy tagu <mapa:N> na SAMYM POCZĄTKU odpowiedzi (po ewentualnych białych znakach)
        // Model powinien zawsze umieszczać <mapa:N> na początku zgodnie z instrukcjami
        var trimmedContent = content.TrimStart();
        var match = Regex.Match(trimmedContent, @"^<mapa:(\d+)>", RegexOptions.IgnoreCase);
        
        // Jeśli nie znaleźliśmy na początku, szukamy pierwszego wystąpienia (fallback)
        if (!match.Success)
        {
            match = Regex.Match(content, @"<mapa:(\d+)>", RegexOptions.IgnoreCase);
        }
        
        if (match.Success && int.TryParse(match.Groups[1].Value, out var mapNumber))
        {
            var baseDir = AppContext.BaseDirectory;
            var imagePath = Path.Combine(baseDir, "Images", $"mapa{mapNumber}.png");
            
            if (File.Exists(imagePath))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new System.Uri(imagePath, System.UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze(); // Freeze dla bezpieczeństwa wątkowego
                    return bitmap;
                }
                catch
                {
                    // W przypadku błędu zwracamy null - obrazek nie zostanie wyświetlony
                    return null;
                }
            }
        }

        return null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}


