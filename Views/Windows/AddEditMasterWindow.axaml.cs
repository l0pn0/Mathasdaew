using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;

namespace MatheeBookingSystem.Views.Windows;

public partial class AddEditMasterWindow : Window
{
    private readonly MasterController masterController;
    private readonly int? masterId;

    public AddEditMasterWindow() : this(null)
    {
    }

    public AddEditMasterWindow(int? masterId)
    {
        InitializeComponent();
        masterController = new MasterController(App.DbContext);
        this.masterId = masterId;

        LoadQualificationLevels();
        LoadUsersForCombo();

        if (masterId.HasValue)
        {
            headerTextBlock.Text = "Редактирование мастера";
            LoadMaster(masterId.Value);
        }
    }

    private void LoadQualificationLevels()
    {
        qualificationLevelComboBox.Items.Clear();
        qualificationLevelComboBox.Items.Add("Junior");
        qualificationLevelComboBox.Items.Add("Middle");
        qualificationLevelComboBox.Items.Add("Middle+");
        qualificationLevelComboBox.Items.Add("Senior");
        qualificationLevelComboBox.Items.Add("Lead");
        qualificationLevelComboBox.SelectedIndex = 3;
    }

    private void LoadUsersForCombo(int? includeUserId = null)
    {
        var users = masterController.GetUserOptionsForMaster(includeUserId)
            .Select(x => new UserComboItem
            {
                UserId = x.UserId,
                DisplayName = x.DisplayName
            })
            .ToList();

        userComboBox.ItemsSource = users;
        if (users.Count > 0)
        {
            userComboBox.SelectedIndex = 0;
        }
    }

    private void LoadMaster(int id)
    {
        var master = masterController.GetMasterById(id);
        if (master is null)
        {
            return;
        }

        LoadUsersForCombo(master.UserId);
        SelectUser(master.UserId);
        SelectQualificationLevel(master.QualificationLevel);
        experienceYearsTextBox.Text = master.ExperienceYears.ToString();
        specialtyTextBox.Text = master.Specialty;
    }

    private void SelectUser(int userId)
    {
        if (userComboBox.ItemsSource is not IEnumerable<UserComboItem> users)
        {
            return;
        }

        var selected = users.FirstOrDefault(x => x.UserId == userId);
        if (selected is not null)
        {
            userComboBox.SelectedItem = selected;
        }
    }

    private void SelectQualificationLevel(string level)
    {
        var levels = qualificationLevelComboBox.Items.Cast<object>().Select(x => x?.ToString() ?? string.Empty).ToList();
        var index = levels.FindIndex(x => x == level);
        if (index >= 0)
        {
            qualificationLevelComboBox.SelectedIndex = index;
        }
    }

    private async void OnSaveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (userComboBox.SelectedItem is not UserComboItem user)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите пользователя.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (qualificationLevelComboBox.SelectedItem is not string level || string.IsNullOrWhiteSpace(level))
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите уровень квалификации.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (!int.TryParse(experienceYearsTextBox.Text, out var experienceYears))
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Стаж заполнен неверно.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        (bool success, string message) result;
        if (masterId.HasValue)
        {
            result = masterController.UpdateMaster(masterId.Value, user.UserId, level, experienceYears, specialtyTextBox.Text ?? string.Empty);
        }
        else
        {
            result = masterController.AddMaster(user.UserId, level, experienceYears, specialtyTextBox.Text ?? string.Empty);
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

    private sealed class UserComboItem
    {
        public int UserId { get; init; }
        public string DisplayName { get; init; } = string.Empty;

        public override string ToString() => DisplayName;
    }
}
