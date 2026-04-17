using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Helpers;
using MatheeBookingSystem.Views.Windows;

namespace MatheeBookingSystem.Views.Pages;

public partial class UsersPage : UserControl
{
    private readonly UserController userController;

    public UsersPage()
    {
        InitializeComponent();
        userController = new UserController(App.DbContext);

        if (!SessionManager.IsInRole("Admin"))
        {
            titleTextBlock.Text = "Раздел доступен только для Admin";
            usersGrid.IsVisible = false;
            actionsPanel.IsVisible = false;
            return;
        }

        LoadUsers();
    }

    private void LoadUsers()
    {
        var allowedRoles = new HashSet<string> { "User", "Moderator", "Admin" };
        var users = userController.GetUsers()
            .Where(x => x.Role != null && allowedRoles.Contains(x.Role.Name))
            .Select(x => new UserGridItem
            {
                Id = x.Id,
                FullName = x.FullName,
                Login = x.Login,
                Phone = x.Phone,
                Email = x.Email,
                Balance = x.Balance,
                Role = x.Role!.Name
            })
            .ToList();

        usersGrid.ItemsSource = users;
    }

    private async void OnAddUserClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var parent = TopLevel.GetTopLevel(this) as Window;
        if (parent is null)
        {
            return;
        }

        var window = new AddEditUserWindow(null);
        await window.ShowDialog(parent);
        LoadUsers();
    }

    private async void OnEditUserClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (usersGrid.SelectedItem is not UserGridItem selected)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите пользователя для редактирования.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (selected.Role == "Admin")
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Изменение пользователей с ролью Admin запрещено.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var parent = TopLevel.GetTopLevel(this) as Window;
        if (parent is null)
        {
            return;
        }

        var window = new AddEditUserWindow(selected.Id);
        await window.ShowDialog(parent);
        LoadUsers();
    }

    private async void OnDeleteUserClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (usersGrid.SelectedItem is not UserGridItem selected)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите пользователя для удаления.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (selected.Role == "Admin")
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Удаление пользователей с ролью Admin запрещено.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var confirm = MessageBoxManager.GetMessageBoxStandard("Подтверждение", $"Удалить пользователя '{selected.FullName}'?", ButtonEnum.YesNo, MsBox.Avalonia.Enums.Icon.Question);
        var confirmResult = await confirm.ShowAsync();
        if (confirmResult != ButtonResult.Yes)
        {
            return;
        }

        var currentUserId = SessionManager.CurrentUser?.Id ?? 0;
        var result = userController.DeleteUser(selected.Id, currentUserId);
        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            LoadUsers();
        }
    }

    private void OnRefreshUsersClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        LoadUsers();
    }

    private sealed class UserGridItem
    {
        public int Id { get; init; }
        public string FullName { get; init; } = string.Empty;
        public string Login { get; init; } = string.Empty;
        public string Phone { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public decimal Balance { get; init; }
        public string Role { get; init; } = string.Empty;
    }
}
