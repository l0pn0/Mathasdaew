using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Data;

namespace MatheeBookingSystem.Views.Windows;

public partial class AddEditServiceWindow : Window
{
    private readonly ServiceController serviceController;
    private readonly int? serviceId;

    public AddEditServiceWindow() : this(null)
    {
    }

    public AddEditServiceWindow(int? serviceId)
    {
        InitializeComponent();
        this.serviceId = serviceId;
        serviceController = new ServiceController(App.DbContext);

        LoadComboboxes();

        if (serviceId.HasValue)
        {
            LoadService(serviceId.Value);
            headerTextBlock.Text = "Редактирование услуги";
        }
    }

    private void LoadComboboxes()
    {
        var categories = serviceController.GetCategories()
            .Select(x => new ComboEntityItem { Id = x.Id, Name = x.Name })
            .ToList();
        categoryComboBox.ItemsSource = categories;
        if (categories.Count > 0)
        {
            categoryComboBox.SelectedIndex = 0;
        }

        var collections = serviceController.GetCollections()
            .Select(x => new ComboEntityItem { Id = x.Id, Name = x.Name })
            .ToList();
        collectionComboBox.ItemsSource = collections;
        if (collections.Count > 0)
        {
            collectionComboBox.SelectedIndex = 0;
        }

        var masters = serviceController.GetMasterOptions()
            .Select(x => new ComboEntityItem { Id = x.Id, Name = x.DisplayName })
            .ToList();
        masterComboBox.ItemsSource = masters;
        if (masters.Count > 0)
        {
            masterComboBox.SelectedIndex = 0;
        }
    }

    private void LoadService(int id)
    {
        var service = serviceController.GetServiceById(id);
        if (service is null)
        {
            return;
        }

        nameTextBox.Text = service.Name;
        descriptionTextBox.Text = service.Description;
        priceTextBox.Text = service.Price.ToString("F2");
        durationTextBox.Text = service.DurationMinutes.ToString();
        imagePathTextBox.Text = service.ImagePath;

        SelectComboItem(categoryComboBox, service.CategoryId);
        SelectComboItem(collectionComboBox, service.CollectionId);

        var primaryMasterId = serviceController.GetPrimaryMasterId(service.Id);
        if (primaryMasterId.HasValue)
        {
            SelectComboItem(masterComboBox, primaryMasterId.Value);
        }
    }

    private static void SelectComboItem(ComboBox comboBox, int id)
    {
        if (comboBox.ItemsSource is IEnumerable<ComboEntityItem> items)
        {
            var selected = items.FirstOrDefault(x => x.Id == id);
            if (selected is not null)
            {
                comboBox.SelectedItem = selected;
            }
        }
    }

    private async void OnSaveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (categoryComboBox.SelectedItem is not ComboEntityItem category || collectionComboBox.SelectedItem is not ComboEntityItem collection)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите категорию и коллекцию.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        if (!decimal.TryParse(priceTextBox.Text, out var price) || !int.TryParse(durationTextBox.Text, out var durationMinutes))
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Цена и длительность заполнены неверно.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var service = new Service
        {
            Id = serviceId ?? 0,
            Name = nameTextBox.Text?.Trim() ?? string.Empty,
            Description = descriptionTextBox.Text?.Trim() ?? string.Empty,
            Price = price,
            DurationMinutes = durationMinutes,
            CategoryId = category.Id,
            CollectionId = collection.Id,
            ImagePath = imagePathTextBox.Text?.Trim() ?? string.Empty
        };

        if (string.IsNullOrWhiteSpace(service.Name))
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Название услуги обязательно.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var selectedMasterId = (masterComboBox.SelectedItem as ComboEntityItem)?.Id;
        var result = serviceId.HasValue
            ? serviceController.UpdateService(service, selectedMasterId)
            : serviceController.AddService(service, selectedMasterId);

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

    private sealed class ComboEntityItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;

        public override string ToString() => Name;
    }
}



