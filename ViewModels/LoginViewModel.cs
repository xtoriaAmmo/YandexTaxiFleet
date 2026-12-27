using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TaxiFleet.Services;
using TaxiFleet.Views;

namespace TaxiFleet.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly AuthService _authService;

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;

    public LoginViewModel(AuthService authService) => _authService = authService;

    [RelayCommand]
    private async Task LoginAsync()
    {
        ErrorMessage = string.Empty;
        try
        {
            var user = await _authService.AuthenticateAsync(Username, Password);
            if (user is null)
            {
                ErrorMessage = "Неверный логин или пароль";
                return;
            }

            var main = new MainWindow
            {
                DataContext = new MainViewModel(App.DriverService, user.Role)
            };
            main.Show();
            LoginWindow.Current?.Close();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Ошибка подключения: {ex.Message}";
        }
    }
}