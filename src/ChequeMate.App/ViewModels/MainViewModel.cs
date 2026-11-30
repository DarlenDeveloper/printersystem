using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChequeMate.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public string ApplicationVersion =>
        typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "unknown";

    public string WindowTitle =>
        $"ChequeMate {ApplicationVersion} - Cheque Printing System";

    [ObservableProperty]
    private object? _currentView;

    [ObservableProperty]
    private string _currentViewName = "New Cheque";

    private readonly IServiceProvider _services;

    public MainViewModel(IServiceProvider services)
    {
        _services = services;
    }

    [RelayCommand]
    private void NavigateToChequeEntry()
    {
        CurrentView = _services.GetService(typeof(ChequeEntryViewModel));
        CurrentViewName = "New Cheque";
    }

    [RelayCommand]
    private void NavigateToPrintQueue()
    {
        CurrentView = _services.GetService(typeof(PrintQueueViewModel));
        CurrentViewName = "Print Queue";
    }
}
