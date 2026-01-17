using System.IO;
using System.Text.Json;

namespace BielikWpfChatDemo.Config;

/// <summary>
/// Konfiguracja połączenia z serwerem modelu (np. LM Studio) i podstawowe parametry zapytań.
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// Bazowy adres API modelu, np. http://localhost:1234/v1/chat/completions
    /// </summary>
    public string ApiUrl { get; set; } = "http://localhost:1234/v1/chat/completions";

    /// <summary>
    /// Nazwa modelu w LM Studio, np. "model:1".
    /// </summary>
    public string Model { get; set; } = "model:1";

    /// <summary>
    /// Opcjonalny prompt systemowy – opis roli asystenta.
    /// </summary>
    public string MessagePrefix { get; set; } =
        "Jesteś pomocnym asystentem Bielik AI. Odpowiadasz po polsku, zwięźle i zrozumiale.";

    /// <summary>
    /// Maksymalna liczba tokenów odpowiedzi modelu.
    /// </summary>
    public int MaxTokens { get; set; } = 256;

    /// <summary>
    /// Temperatura próbkowania (0-2). Niższa = bardziej deterministyczne odpowiedzi.
    /// </summary>
    public float Temperature { get; set; } = 0.7f;

    /// <summary>
    /// Włącza/wyłącza RAG (wyszukiwanie w dokumentach tekstowych i wybór map).
    /// </summary>
    public bool EnableRag { get; set; } = true;

    public static AppSettings Load()
    {
        var baseDir = AppContext.BaseDirectory;
        var configPath = Path.Combine(baseDir, "Config", "appsettings.json");

        if (!File.Exists(configPath))
        {
            var defaultSettings = new AppSettings();
            Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
            File.WriteAllText(
                configPath,
                JsonSerializer.Serialize(defaultSettings, new JsonSerializerOptions { WriteIndented = true }));
            return defaultSettings;
        }

        var json = File.ReadAllText(configPath);
        var settings = JsonSerializer.Deserialize<AppSettings>(json);
        return settings ?? new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        var baseDir = AppContext.BaseDirectory;
        var configPath = Path.Combine(baseDir, "Config", "appsettings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(configPath, json);
    }
}

