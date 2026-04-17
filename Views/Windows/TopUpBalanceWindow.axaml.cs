using System.Linq;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Helpers;

namespace MatheeBookingSystem.Views.Windows;

public partial class TopUpBalanceWindow : Window
{
    private readonly UserController userController;

    public TopUpBalanceWindow()
    {
        InitializeComponent();
        userController = new UserController(App.DbContext);
    }

    private async void OnTopUpClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (SessionManager.CurrentUser is null)
        {
            return;
        }

        if (!decimal.TryParse(amountTextBox.Text, out var amount))
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Некорректная сумма.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var result = userController.TopUpBalance(SessionManager.CurrentUser.Id, amount, cardMaskTextBox.Text ?? "**** **** **** 0000");
        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            var updated = App.DbContext.Users.FirstOrDefault(x => x.Id == SessionManager.CurrentUser.Id);
            if (updated is not null)
            {
                updated.Role = App.DbContext.Roles.FirstOrDefault(r => r.Id == updated.RoleId);
                SessionManager.SetCurrentUser(updated);
            }

            Close();
        }
    }

    private void OnCancelClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close();
    }
}



