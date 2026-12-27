using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TaxiFleet.Models;
using TaxiFleet.Services;
using TaxiFleet.Views;

namespace TaxiFleet.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DriverService _driverService;

    public string Role { get; }

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private Driver? _selectedDriver;

    
    [ObservableProperty] private ObservableCollection<Driver> _drivers = new();

    private bool IsAdmin =>
        string.Equals(Role?.Trim(), "admin", StringComparison.OrdinalIgnoreCase);

    private bool IsManager =>
        string.Equals(Role?.Trim(), "manager", StringComparison.OrdinalIgnoreCase);

    public bool CanCreate => IsAdmin || IsManager;
    public bool CanEditOrDelete => IsAdmin;

    public MainViewModel(DriverService driverService, string role)
    {
        _driverService = driverService;
        Role = role;
        _ = ReloadAsync();
    }

    partial void OnSearchTextChanged(string value) => _ = ReloadAsync();

    [RelayCommand]
    private async Task LoadAsync() => await ReloadAsync();

    // Мгновенно убираем строку из текущей коллекции
    public void RemoveFromList(string id)
    {
        var item = Drivers.FirstOrDefault(d => d.Id == id);
        if (item != null)
        {
            Drivers.Remove(item);
        }
        if (SelectedDriver?.Id == id)
        {
            SelectedDriver = null;
        }
    }

    public async Task ReloadAsync()
    {
        try
        {
            var list = await _driverService.GetAllAsync(SearchText);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                SelectedDriver = null;
                
                Drivers = new ObservableCollection<Driver>(list);
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MainViewModel] Ошибка загрузки: {ex}");
        }
    }

    [RelayCommand]
    private void OpenDetails()
    {
        if (SelectedDriver is null) return;

        var vm = new DriverDetailsViewModel(_driverService, SelectedDriver, Role, isNew: false);
        var win = new DriverDetailsWindow { DataContext = vm };
        win.ShowDialog(MainWindow.Current!);
    }

    [RelayCommand]
    private void Create()
    {
        var empty = new Driver
        {
            EmploymentType = "Парковый",
            PassportPhotoCheck = false,
            SnilsCheck = false,
            DriverLicensePhotoCheck = false
        };

        var vm = new DriverDetailsViewModel(_driverService, empty, Role, isNew: true);
        var win = new DriverDetailsWindow { DataContext = vm };
        win.ShowDialog(MainWindow.Current!);
    }
}