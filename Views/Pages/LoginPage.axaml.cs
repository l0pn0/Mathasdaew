using System;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Helpers;

namespace MatheeBookingSystem.Views.Pages;

public partial class LoginPage : UserControl
{
    private readonly AuthController authController;

    public event Action? LoginSucceeded;
    public event Action? RegisterRequested;

    public LoginPage()
    {
        InitializeComponent();
        authController = new AuthController(App.DbContext);
    }

    private async void OnLoginClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var login = loginTextBox.Text?.Trim() ?? string.Empty;
        var password = passwordTextBox.Text?.Trim() ?? string.Empty;

        try
        {
            var user = authController.Login(login, password);
            if (user is null)
            {
                var failBox = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Неверный логин или пароль.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
                await failBox.ShowAsync();
                return;
            }

            SessionManager.SetCurrentUser(user);
            LoginSucceeded?.Invoke();
        }
        catch (Exception ex)
        {
            var failBox = MessageBoxManager.GetMessageBoxStandard("Ошибка", $"Не удалось выполнить вход: {ex.Message}", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await failBox.ShowAsync();
        }
    }

    private void OnRegisterClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        RegisterRequested?.Invoke();
    }
}

