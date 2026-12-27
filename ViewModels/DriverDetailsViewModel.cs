using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Npgsql;
using TaxiFleet.Models;
using TaxiFleet.Services;
using TaxiFleet.Views;

namespace TaxiFleet.ViewModels;

public partial class DriverDetailsViewModel : ObservableObject
{
    private readonly DriverService _driverService;
    private readonly Driver _driver;
    private readonly string _role;
    private readonly bool _isNew;

    public string Id => _driver.Id;

    [ObservableProperty] private string _fullName = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _city = string.Empty;
    [ObservableProperty] private string _employmentType = string.Empty;
    [ObservableProperty] private bool _passportPhotoCheck;
    [ObservableProperty] private bool _snilsCheck;
    [ObservableProperty] private bool _driverLicensePhotoCheck;

    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private string _errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public List<string> EmploymentTypes { get; } = new()
    {
        "Парковый",
        "Парковый самозанятый (ПСМЗ)"
    };

    private bool IsAdmin =>
        string.Equals(_role?.Trim(), "admin", StringComparison.OrdinalIgnoreCase);

    private bool IsManager =>
        string.Equals(_role?.Trim(), "manager", StringComparison.OrdinalIgnoreCase);

    public bool CanEditOrDelete => !_isNew && IsAdmin;

    public bool CanChangeEmploymentType => _isNew && (IsAdmin || IsManager);

    public bool CanEditChecks => IsAdmin && IsEditing;

    public DriverDetailsViewModel(
        DriverService driverService,
        Driver driver,
        string role,
        bool isNew = false)
    {
        _driverService = driverService;
        _driver = driver;
        _role = role;
        _isNew = isNew;

        if (_isNew && string.IsNullOrWhiteSpace(_driver.Id))
        {
            _driver.Id = IdGenerator.Generate(12);
            OnPropertyChanged(nameof(Id));
        }

        FullName = driver.FullName;
        Phone = driver.Phone;
        City = driver.City;
        EmploymentType = string.IsNullOrWhiteSpace(driver.EmploymentType)
            ? EmploymentTypes[0]
            : driver.EmploymentType;

        PassportPhotoCheck = driver.PassportPhotoCheck;
        SnilsCheck = driver.SnilsCheck;
        DriverLicensePhotoCheck = driver.DriverLicensePhotoCheck;

        IsEditing = isNew;
    }

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));
    partial void OnIsEditingChanged(bool value) => OnPropertyChanged(nameof(CanEditChecks));

    [RelayCommand]
    private void StartEdit()
    {
        if (!CanEditOrDelete) return;
        ErrorMessage = string.Empty;
        IsEditing = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(FullName))
        {
            ErrorMessage = "ФИО обязательно для заполнения";
            return;
        }
        if (string.IsNullOrWhiteSpace(Phone))
        {
            ErrorMessage = "Телефон обязателен для заполнения";
            return;
        }
        if (!Regex.IsMatch(Phone.Trim(), @"^[+0-9\s\-\(\)]{10,20}$"))
        {
            ErrorMessage = "Телефон должен быть в корректном формате (например, +79991234567)";
            return;
        }
        if (string.IsNullOrWhiteSpace(City))
        {
            ErrorMessage = "Город обязателен для заполнения";
            return;
        }
        if (string.IsNullOrWhiteSpace(EmploymentType))
        {
            ErrorMessage = "Выберите вид занятости";
            return;
        }

        try
        {
            if (_isNew)
            {
                var newDriver = new Driver
                {
                    Id = _driver.Id,
                    FullName = FullName.Trim(),
                    Phone = Phone.Trim(),
                    City = City.Trim(),
                    EmploymentType = EmploymentType,
                    PassportPhotoCheck = IsManager ? false : PassportPhotoCheck,
                    SnilsCheck = IsManager ? false : SnilsCheck,
                    DriverLicensePhotoCheck = IsManager ? false : DriverLicensePhotoCheck
                };

                await _driverService.CreateAsync(newDriver);
            }
            else
            {
                _driver.FullName = FullName.Trim();
                _driver.Phone = Phone.Trim();
                _driver.City = City.Trim();
                _driver.PassportPhotoCheck = PassportPhotoCheck;
                _driver.SnilsCheck = SnilsCheck;
                _driver.DriverLicensePhotoCheck = DriverLicensePhotoCheck;

                await _driverService.UpdateAsync(_driver);
            }

            
            await RefreshMainListAsync();
            CloseWindow();
        }
        catch (PostgresException pex) when (pex.SqlState == "23505")
        {
            ErrorMessage = "Водитель с таким телефоном уже существует";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SaveAsync] error: {ex}");
            ErrorMessage = $"Ошибка сохранения: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        Console.WriteLine($"[DeleteAsync] click. Id='{_driver.Id}', isNew={_isNew}, role='{_role}', can={CanEditOrDelete}");

        if (!CanEditOrDelete || _isNew) return;
        if (string.IsNullOrWhiteSpace(_driver.Id))
        {
            ErrorMessage = "Не удалось удалить: пустой ID водителя";
            return;
        }

        ErrorMessage = string.Empty;
        try
        {
            var rows = await _driverService.DeleteAsync(_driver.Id);
            Console.WriteLine($"[DeleteAsync] deleted rows = {rows}");

            if (rows == 0)
            {
                ErrorMessage = "Водитель не найден в базе (возможно, уже удалён)";
                return;
            }

            
            await RefreshMainListAsync(_driver.Id);
            CloseWindow();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DeleteAsync] error: {ex}");
            ErrorMessage = $"Ошибка удаления: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Close() => CloseWindow();

    private void CloseWindow()
    {
        if (Application.Current?.ApplicationLifetime
            is IClassicDesktopStyleApplicationLifetime desktop)
        {
            IReadOnlyList<Window> windows = desktop.Windows;
            foreach (var w in windows)
            {
                if (ReferenceEquals(w.DataContext, this))
                {
                    w.Close();
                    break;
                }
            }
        }
    }

    
    private async Task RefreshMainListAsync(string? deletedId = null)
    {
        MainViewModel? main = MainWindow.Current?.DataContext as MainViewModel;

        if (main is null &&
            Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            foreach (var w in desktop.Windows)
            {
                if (w.DataContext is MainViewModel m)
                {
                    main = m;
                    break;
                }
            }
        }

        if (main is null)
        {
            Console.WriteLine("[RefreshMainListAsync] MainViewModel не найдена!");
            return;
        }

        if (!string.IsNullOrWhiteSpace(deletedId))
        {
            await Dispatcher.UIThread.InvokeAsync(() => main.RemoveFromList(deletedId));
        }

        await main.ReloadAsync();
    }
}