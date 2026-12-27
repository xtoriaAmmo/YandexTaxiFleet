using Avalonia.Controls;

namespace TaxiFleet.Views;

public partial class LoginWindow : Window
{
    public static LoginWindow? Current { get; private set; }

    public LoginWindow()
    {
        InitializeComponent();
        Current = this;
    }
}