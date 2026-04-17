using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Helpers;

namespace MatheeBookingSystem.Views.Windows;

public partial class AddAppointmentWindow : Window
{
    private readonly int serviceId;
    private readonly AppointmentController appointmentController;

    public AddAppointmentWindow() : this(0, "Не выбрано")
    {
    }

    public AddAppointmentWindow(int serviceId, string serviceName)
    {
        InitializeComponent();
        this.serviceId = serviceId;
        appointmentController = new AppointmentController(App.DbContext);

        serviceNameTextBlock.Text = $"Услуга: {serviceName}";
        LoadMasters();
        appointmentDatePicker.SelectedDate = DateTimeOffset.Now.Date;
    }

    private void LoadMasters()
    {
        var masters = appointmentController.GetMastersForService(serviceId)
            .Select(x => new MasterItem
            {
                Id = x.Id,
                Name = $"{x.User?.FullName} ({x.Specialty})"
            }).ToList();

        masterComboBox.ItemsSource = masters;
        if (masters.Count > 0)
        {
            masterComboBox.SelectedIndex = 0;
        }
    }

    private async void OnCreateClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (SessionManager.CurrentUser is null)
        {
            return;
        }

        if (masterComboBox.SelectedItem is not MasterItem master)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите мастера.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (!appointmentDatePicker.SelectedDate.HasValue || !TimeSpan.TryParse(appointmentTimeTextBox.Text, out var time))
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Некорректные дата или время.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var date = appointmentDatePicker.SelectedDate.Value.DateTime.Date + time;
        var result = appointmentController.AddAppointment(SessionManager.CurrentUser.Id, serviceId, master.Id, date);

        var text = result.success
            ? $"Запись создана. Ваш номер очереди: {result.queueNumber}."
            : result.message;
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", text, ButtonEnum.Ok, result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error);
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

    private sealed class MasterItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public override string ToString() => Name;
    }
}



