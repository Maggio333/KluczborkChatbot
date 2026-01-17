using System.Configuration;
using System.Data;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;

namespace BielikWpfChatDemo;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Konfiguracja Dependency Injection
        var services = new ServiceCollection();
        services.AddApplicationServices();
        ServiceProvider = services.BuildServiceProvider();

        // Walidacja konfiguracji przy starcie
        var configLoader = ServiceProvider.GetRequiredService<Services.RAG.IConfigurationLoader>();
        var validationErrors = configLoader.ValidateConfiguration();
        if (validationErrors.Count > 0)
        {
            var errorMessage = "Błędy konfiguracji:\n\n" + string.Join("\n", validationErrors);
            MessageBox.Show(errorMessage, "Błąd konfiguracji", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

