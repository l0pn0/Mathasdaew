using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;

namespace MatheeBookingSystem.Views.Windows;

public partial class AddEditUserWindow : Window
{
    private readonly UserController userController;
    private readonly int? userId;

    public AddEditUserWindow() : this(null)
    {
    }

    public AddEditUserWindow(int? userId)
    {
        InitializeComponent();
        userController = new UserController(App.DbContext);
        this.userId = userId;

        LoadRoles();

        if (userId.HasValue)
        {
            headerTextBlock.Text = "Редактирование пользователя";
            passwordTextBlock.Text = "Новый пароль (пусто = не менять)";
            passwordTextBox.Watermark = "Оставьте пустым, чтобы не менять пароль";
            LoadUser(userId.Value);
        }
    }

    private void LoadRoles()
    {
        var roles = userController.GetManageRoles()
            .Select(x => new RoleComboItem { Id = x.Id, Name = x.Name })
            .ToList();

        roleComboBox.ItemsSource = roles;
        if (roles.Count > 0)
        {
            roleComboBox.SelectedIndex = 0;
        }
    }

    private void LoadUser(int id)
    {
        var user = userController.GetUserById(id);
        if (user is null)
        {
            return;
        }

        fullNameTextBox.Text = user.FullName;
        loginTextBox.Text = user.Login;
        phoneTextBox.Text = user.Phone;
        emailTextBox.Text = user.Email;
        balanceTextBox.Text = user.Balance.ToString("F2", CultureInfo.InvariantCulture);

        if (roleComboBox.ItemsSource is IEnumerable<RoleComboItem> roles)
        {
            var selected = roles.FirstOrDefault(x => x.Id == user.RoleId);
            if (selected is not null)
            {
                roleComboBox.SelectedItem = selected;
            }
        }
    }

    private async void OnSaveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (roleComboBox.SelectedItem is not RoleComboItem role)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите роль.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (!decimal.TryParse(balanceTextBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var balance)
            && !decimal.TryParse(balanceTextBox.Text, NumberStyles.Any, CultureInfo.CurrentCulture, out balance))
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Некорректный баланс.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        (bool success, string message) result;
        if (userId.HasValue)
        {
            result = userController.UpdateUser(
                userId.Value,
                fullNameTextBox.Text ?? string.Empty,
                loginTextBox.Text ?? string.Empty,
                passwordTextBox.Text,
                phoneTextBox.Text ?? string.Empty,
                emailTextBox.Text ?? string.Empty,
                balance,
                role.Id);
        }
        else
        {
            result = userController.AddUser(
                fullNameTextBox.Text ?? string.Empty,
                loginTextBox.Text ?? string.Empty,
                passwordTextBox.Text ?? string.Empty,
                phoneTextBox.Text ?? string.Empty,
                emailTextBox.Text ?? string.Empty,
                balance,
                role.Id);
        }

        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            Close();
        }
    }

    private void OnCancelClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close();
    }

    private sealed class RoleComboItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;

        public override string ToString() => Name;
    }
}
