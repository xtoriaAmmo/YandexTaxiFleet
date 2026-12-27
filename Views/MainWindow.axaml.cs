using Avalonia.Controls;
using Avalonia.Input;
using TaxiFleet.ViewModels;

namespace TaxiFleet.Views;

public partial class MainWindow : Window
{
    public static MainWindow? Current { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        Current = this;
    }

    private void OnRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.OpenDetailsCommand.CanExecute(null))
        {
            vm.OpenDetailsCommand.Execute(null);
        }
    }
}