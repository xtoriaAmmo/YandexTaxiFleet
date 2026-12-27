using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using TaxiFleet.Services;
using TaxiFleet.ViewModels;
using TaxiFleet.Views;

namespace TaxiFleet;

public partial class App : Application
{
    
    public static DriverService DriverService { get; private set; } = null!;
    public static AuthService AuthService { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        
        var connString = Program.Configuration
            .GetSection("ConnectionStrings")["Postgres"]!;

        var factory = new ConnectionFactory(connString);
        AuthService = new AuthService(factory);
        DriverService = new DriverService(factory);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            
            desktop.MainWindow = new LoginWindow
            {
                DataContext = new LoginViewModel(AuthService)
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}