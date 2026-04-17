using System;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;

namespace MatheeBookingSystem.Views.Pages;

public partial class RegisterPage : UserControl
{
    private readonly AuthController authController;

    public event Action? BackRequested;
    public event Action? RegisterCompleted;

    public RegisterPage()
    {
        InitializeComponent();
        authController = new AuthController(App.DbContext);
    }

    private async void OnRegisterClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var result = authController.Register(
            fullNameTextBox.Text?.Trim() ?? string.Empty,
            loginTextBox.Text?.Trim() ?? string.Empty,
            passwordTextBox.Text?.Trim() ?? string.Empty,
            phoneTextBox.Text?.Trim() ?? string.Empty,
            emailTextBox.Text?.Trim() ?? string.Empty);

        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успешно" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            RegisterCompleted?.Invoke();
        }
    }

    private void OnBackClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        BackRequested?.Invoke();
    }
}

