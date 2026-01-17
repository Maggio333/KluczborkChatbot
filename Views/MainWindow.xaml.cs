using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using BielikWpfChatDemo.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace BielikWpfChatDemo.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        
        // Używamy DI do utworzenia ViewModel
        var chatService = App.ServiceProvider.GetRequiredService<BielikWpfChatDemo.Services.BielikChatService>();
        DataContext = new MainViewModel(chatService);
    }
}
