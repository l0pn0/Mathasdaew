using System;
using System.Linq;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Helpers;

namespace MatheeBookingSystem.Views.Pages;

public partial class AppointmentsPage : UserControl
{
    private readonly AppointmentController appointmentController;
    private readonly MasterController masterController;
    private int currentMasterId;

    public AppointmentsPage()
    {
        InitializeComponent();
        appointmentController = new AppointmentController(App.DbContext);
        masterController = new MasterController(App.DbContext);

        masterActionsPanel.IsVisible = SessionManager.IsInRole("Master");

        if (SessionManager.IsInRole("Master") && SessionManager.CurrentUser is not null)
        {
            var master = masterController.GetByUserId(SessionManager.CurrentUser.Id);
            currentMasterId = master?.Id ?? 0;
        }

        LoadAppointments();
    }

    private void LoadAppointments()
    {
        var appointments = appointmentController.GetAppointmentsForCurrentSession();
        if (SessionManager.IsInRole("User") && SessionManager.CurrentUser is not null)
        {
            appointments = appointments.Where(x => x.UserId == SessionManager.CurrentUser.Id).ToList();
        }
        else if (SessionManager.IsInRole("Master") && currentMasterId > 0)
        {
            appointments = appointments.Where(x => x.MasterId == currentMasterId).ToList();
        }

        appointmentsGrid.ItemsSource = appointments.Select(x => new AppointmentGridItem
        {
            Id = x.Id,
            Client = x.User?.FullName ?? "-",
            Service = x.Service?.Name ?? "-",
            Master = x.Master?.User?.FullName ?? "-",
            AppointmentDate = x.AppointmentDate.Kind == DateTimeKind.Utc ? x.AppointmentDate.ToLocalTime() : x.AppointmentDate,
            QueueNumber = x.QueueNumber,
            Status = x.Status,
            CreatedAt = x.CreatedAt.Kind == DateTimeKind.Utc ? x.CreatedAt.ToLocalTime() : x.CreatedAt
        }).ToList();
    }

    private async void OnCompleteAppointmentClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!SessionManager.IsInRole("Master"))
        {
            return;
        }

        if (currentMasterId <= 0)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Профиль мастера не найден.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (appointmentsGrid.SelectedItem is not AppointmentGridItem selected)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите запись для завершения.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var result = appointmentController.CompleteAppointmentByMaster(selected.Id, currentMasterId);
        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            LoadAppointments();
        }
    }

    private async void OnCancelAppointmentClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!SessionManager.IsInRole("Master"))
        {
            return;
        }

        if (currentMasterId <= 0)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Профиль мастера не найден.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (appointmentsGrid.SelectedItem is not AppointmentGridItem selected)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите запись для отмены.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var confirm = MessageBoxManager.GetMessageBoxStandard("Подтверждение", "Отменить запись и вернуть деньги клиенту?", ButtonEnum.YesNo, MsBox.Avalonia.Enums.Icon.Question);
        var confirmResult = await confirm.ShowAsync();
        if (confirmResult != ButtonResult.Yes)
        {
            return;
        }

        var result = appointmentController.CancelAppointmentByMaster(selected.Id, currentMasterId);
        var icon = result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, icon);
        await box.ShowAsync();

        if (result.success)
        {
            LoadAppointments();
        }
    }

    private void OnRefreshAppointmentsClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        LoadAppointments();
    }

    private sealed class AppointmentGridItem
    {
        public int Id { get; init; }
        public string Client { get; init; } = string.Empty;
        public string Service { get; init; } = string.Empty;
        public string Master { get; init; } = string.Empty;
        public DateTime AppointmentDate { get; init; }
        public int QueueNumber { get; init; }
        public string Status { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
    }
}
