using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using BielikWpfChatDemo.Config;
using BielikWpfChatDemo.Models;
using BielikWpfChatDemo.Services;

namespace BielikWpfChatDemo.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly AppSettings _settings;
    private readonly BielikChatService _chatService;
    private CancellationTokenSource _cts = new();

    private string _userInput = string.Empty;
    private bool _isBusy;
    private string _status = "Model: sprawdzam połączenie z LM Studio…";
    private string _debugInfo = string.Empty;
    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public string UserInput
    {
        get => _userInput;
        set => SetProperty(ref _userInput, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                (SendCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (ResetCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string DebugInfo
    {
        get => _debugInfo;
        set => SetProperty(ref _debugInfo, value);
    }

    public ICommand SendCommand { get; }
    public ICommand ResetCommand { get; }

    public MainViewModel(BielikChatService chatService)
    {
        _settings = AppSettings.Load();
        _chatService = chatService;
        SendCommand = new AsyncRelayCommand(ScheduleSendAsync, () => !IsBusy);
        ResetCommand = new AsyncRelayCommand(ResetAsync, () => !IsBusy);

        // Fire-and-forget health-check na starcie, żeby status od razu odzwierciedlał stan modelu.
        _ = CheckHealthAsync();
    }

    private async Task CheckHealthAsync()
    {
        try
        {
            var ok = await _chatService.CheckHealthAsync(_cts.Token);
            Status = ok
                ? "Model: ONLINE (LM Studio)"
                : "Model: OFFLINE – sprawdź LM Studio na http://localhost:1234";
        }
        catch
        {
            Status = "Model: OFFLINE – sprawdź LM Studio na http://localhost:1234";
        }
    }

    private async Task ScheduleSendAsync()
    {
        if (string.IsNullOrWhiteSpace(UserInput))
        {
            return;
        }

        IsBusy = true;
        Status = "Model: myśli…";

        var userText = UserInput;
        UserInput = string.Empty;

        // Dodaj lokalnie wiadomość użytkownika i pustą odpowiedź asystenta.
        var userMessage = new ChatMessage { Role = ChatRole.User, Content = userText };
        Messages.Add(userMessage);

        var assistantMessage = new ChatMessage { Role = ChatRole.Assistant, Content = string.Empty };
        Messages.Add(assistantMessage);

        var progress = new Progress<string>(token =>
        {
            // ChatMessage implementuje INotifyPropertyChanged, więc sama zmiana Content
            // odświeży UI bez potrzeby wzywania OnPropertyChanged na kolekcji.
            assistantMessage.Content += token;
        });

        try
        {
            // Pobierz debug info (temat + mapa) z serwisu
            var (ok, topicId, mapNumber) = await _chatService.SendAsync(userText, progress, _cts.Token);
            
            // Aktualizuj debug info
            var debugParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(topicId))
            {
                debugParts.Add($"Temat: {topicId}");
            }
            if (mapNumber.HasValue)
            {
                debugParts.Add($"Mapa: {mapNumber}");
            }
            DebugInfo = debugParts.Count > 0 ? string.Join(" | ", debugParts) : string.Empty;
            
            Status = ok
                ? "Model: gotowy"
                : "Model: OFFLINE – sprawdź LM Studio na http://localhost:1234";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResetAsync()
    {
        // przerwij wszystkie bieżące operacje
        _cts.Cancel();
        _cts.Dispose();
        _cts = new CancellationTokenSource();

        // wyczyść historię i UI
        _chatService.Reset();
        Messages.Clear();
        UserInput = string.Empty;

        IsBusy = false;
        Status = "Model: sprawdzam połączenie z LM Studio…";
        DebugInfo = string.Empty;

        // sprawdź ponownie health, ale nie blokuj UI
        await CheckHealthAsync();
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        _chatService.Dispose();
    }
}

public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _execute;
    private readonly Func<bool>? _canExecute;
    private bool _isExecuting;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter)
    {
        if (_isExecuting) return false;
        return _canExecute?.Invoke() ?? true;
    }

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
            return;

        try
        {
            _isExecuting = true;
            RaiseCanExecuteChanged();
            await _execute();
        }
        finally
        {
            _isExecuting = false;
            RaiseCanExecuteChanged();
        }
    }

    public event EventHandler? CanExecuteChanged;

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

