using System;
using System.Linq;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Helpers;
using MatheeBookingSystem.Views.Windows;

namespace MatheeBookingSystem.Views.Pages;

public partial class MastersPage : UserControl
{
    private readonly MasterController masterController;
    private readonly bool isMaster;
    private readonly bool isModerator;
    private readonly bool isAdmin;

    public MastersPage()
    {
        InitializeComponent();
        masterController = new MasterController(App.DbContext);

        isMaster = SessionManager.IsInRole("Master");
        isModerator = SessionManager.IsInRole("Moderator");
        isAdmin = SessionManager.IsInRole("Admin");

        adminActionsPanel.IsVisible = isAdmin;

        sendRequestButton.IsVisible = isMaster;
        qualificationRequestTextBox.IsVisible = isMaster;

        moderationHeaderTextBlock.IsVisible = isModerator;
        qualificationRequestsGrid.IsVisible = isModerator;
        moderationActionsPanel.IsVisible = isModerator;

        InitializeQualificationLevels();
        LoadMasters();

        if (isModerator)
        {
            LoadQualificationRequests();
        }
    }

    private void LoadMasters()
    {
        mastersGrid.ItemsSource = masterController.GetMasters().Select(x => new MasterGridItem
        {
            Id = x.Id,
            FullName = x.User?.FullName ?? "-",
            Login = x.User?.Login ?? "-",
            Specialty = x.Specialty,
            QualificationLevel = x.QualificationLevel,
            ExperienceYears = x.ExperienceYears
        }).ToList();
    }

    private void InitializeQualificationLevels()
    {
        qualificationLevelComboBox.Items.Clear();
        qualificationLevelComboBox.Items.Add("Junior");
        qualificationLevelComboBox.Items.Add("Middle");
        qualificationLevelComboBox.Items.Add("Middle+");
        qualificationLevelComboBox.Items.Add("Senior");
        qualificationLevelComboBox.Items.Add("Lead");
        qualificationLevelComboBox.SelectedIndex = 3;
    }

    private void LoadQualificationRequests()
    {
        var requests = masterController.GetQualificationRequests()
            .Select(x => new QualificationRequestGridItem
            {
                Id = x.Id,
                MasterFullName = x.Master?.User?.FullName ?? "-",
                CurrentQualificationLevel = x.Master?.QualificationLevel ?? "-",
                RequestText = x.RequestText,
                Status = x.Status,
                CreatedAt = x.CreatedAt.Kind == DateTimeKind.Utc ? x.CreatedAt.ToLocalTime() : x.CreatedAt
            })
            .ToList();

        qualificationRequestsGrid.ItemsSource = requests;
    }

    private async void OnAddMasterClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!isAdmin)
        {
            return;
        }

        var parent = TopLevel.GetTopLevel(this) as Window;
        if (parent is null)
        {
            return;
        }

        var window = new AddEditMasterWindow(null);
        await window.ShowDialog(parent);
        LoadMasters();
    }

    private async void OnEditMasterClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!isAdmin)
        {
            return;
        }

        if (mastersGrid.SelectedItem is not MasterGridItem selected)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите мастера для редактирования.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var parent = TopLevel.GetTopLevel(this) as Window;
        if (parent is null)
        {
            return;
        }

        var window = new AddEditMasterWindow(selected.Id);
        await window.ShowDialog(parent);
        LoadMasters();
    }

    private async void OnDeleteMasterClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!isAdmin)
        {
            return;
        }

        if (mastersGrid.SelectedItem is not MasterGridItem selected)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите мастера для удаления.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var confirm = MessageBoxManager.GetMessageBoxStandard("Подтверждение", $"Удалить мастера '{selected.FullName}'?", ButtonEnum.YesNo, MsBox.Avalonia.Enums.Icon.Question);
        var confirmResult = await confirm.ShowAsync();
        if (confirmResult != ButtonResult.Yes)
        {
            return;
        }

        var result = masterController.DeleteMaster(selected.Id);
        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            LoadMasters();
            if (isModerator)
            {
                LoadQualificationRequests();
            }
        }
    }

    private void OnRefreshMastersClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        LoadMasters();
    }

    private async void OnSendRequestClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (SessionManager.CurrentUser is null)
        {
            return;
        }

        var master = masterController.GetByUserId(SessionManager.CurrentUser.Id);
        if (master is null)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Профиль мастера не найден.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var result = masterController.SendQualificationRequest(master.Id, qualificationRequestTextBox.Text ?? string.Empty);
        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            qualificationRequestTextBox.Text = string.Empty;
        }
    }

    private async void OnApproveRequestClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (qualificationRequestsGrid.SelectedItem is not QualificationRequestGridItem selectedRequest)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите заявку в таблице.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (selectedRequest.Status != "На рассмотрении")
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Обрабатывать можно только заявки со статусом 'На рассмотрении'.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (qualificationLevelComboBox.SelectedItem is not string newLevel || string.IsNullOrWhiteSpace(newLevel))
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите новый уровень квалификации.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var result = masterController.ApproveQualificationRequest(selectedRequest.Id, newLevel);
        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            LoadMasters();
            LoadQualificationRequests();
        }
    }

    private async void OnRejectRequestClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (qualificationRequestsGrid.SelectedItem is not QualificationRequestGridItem selectedRequest)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите заявку в таблице.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (selectedRequest.Status != "На рассмотрении")
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Обрабатывать можно только заявки со статусом 'На рассмотрении'.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var result = masterController.RejectQualificationRequest(selectedRequest.Id);
        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            LoadQualificationRequests();
        }
    }

    private void OnRefreshRequestsClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        LoadQualificationRequests();
    }

    private sealed class MasterGridItem
    {
        public int Id { get; init; }
        public string FullName { get; init; } = string.Empty;
        public string Login { get; init; } = string.Empty;
        public string Specialty { get; init; } = string.Empty;
        public string QualificationLevel { get; init; } = string.Empty;
        public int ExperienceYears { get; init; }
    }

    private sealed class QualificationRequestGridItem
    {
        public int Id { get; init; }
        public string MasterFullName { get; init; } = string.Empty;
        public string CurrentQualificationLevel { get; init; } = string.Empty;
        public string RequestText { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
    }
}
