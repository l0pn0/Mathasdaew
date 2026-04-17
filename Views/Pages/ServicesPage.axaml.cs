using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Helpers;
using MatheeBookingSystem.Views.Windows;

namespace MatheeBookingSystem.Views.Pages;

public partial class ServicesPage : UserControl
{
    private readonly ServiceController serviceController;
    private readonly AppointmentController appointmentController;
    private readonly Action refreshCurrentUserInfoAction;
    private readonly Action openReviewsPageAction;

    private int currentPage = 1;
    private const int pageSize = 3;
    private int totalPages = 1;
    private string selectedCategoryName = string.Empty;

    public ServicesPage() : this(() => { }, () => { })
    {
    }

    public ServicesPage(Action refreshCurrentUserInfoAction, Action openReviewsPageAction)
    {
        InitializeComponent();
        serviceController = new ServiceController(App.DbContext);
        appointmentController = new AppointmentController(App.DbContext);
        this.refreshCurrentUserInfoAction = refreshCurrentUserInfoAction;
        this.openReviewsPageAction = openReviewsPageAction;

        addServiceButton.IsVisible = SessionManager.IsAdminOrModerator();
        sortComboBox.Items.Clear();
        sortComboBox.Items.Add("А-Я");
        sortComboBox.Items.Add("Я-А");
        sortComboBox.SelectedIndex = 0;

        LoadCollections();
        LoadServices();
    }

    private void LoadCollections()
    {
        var items = new List<CollectionFilterItem> { new() { Id = 0, Name = "Все коллекции" } };
        items.AddRange(serviceController.GetCollections().Select(x => new CollectionFilterItem
        {
            Id = x.Id,
            Name = x.Name
        }));

        collectionComboBox.Items.Clear();
        foreach (var item in items)
        {
            collectionComboBox.Items.Add(item);
        }

        collectionComboBox.SelectedIndex = 0;
    }

    private void LoadServices()
    {
        try
        {
            var selectedCollection = collectionComboBox.SelectedItem as CollectionFilterItem;
            var options = new ServiceFilterOptions
            {
                CurrentPage = currentPage,
                PageSize = pageSize,
                SearchText = searchTextBox.Text ?? string.Empty,
                CollectionId = selectedCollection is null || selectedCollection.Id == 0 ? null : selectedCollection.Id,
                CategoryName = selectedCategoryName,
                SortDescending = sortComboBox.SelectedIndex == 1
            };

            var result = serviceController.GetServices(options);
            totalPages = result.TotalPages;
            currentPage = result.CurrentPage;

            cardsPanel.Children.Clear();
            foreach (var item in result.Items)
            {
                cardsPanel.Children.Add(BuildServiceCard(item));
            }

            prevPageButton.IsEnabled = currentPage > 1;
            nextPageButton.IsEnabled = currentPage < totalPages;
            pageIndicatorTextBlock.Text = $"Страница {currentPage} из {totalPages} | Всего услуг: {result.TotalCount}";
        }
        catch (Exception ex)
        {
            cardsPanel.Children.Clear();
            cardsPanel.Children.Add(new TextBlock
            {
                Text = $"Ошибка загрузки: {ex.Message}",
                Foreground = Brushes.DarkRed
            });
            pageIndicatorTextBlock.Text = "Страница 0 из 0";
        }
    }

    private Control BuildServiceCard(ServiceListItem service)
    {
        var border = new Border
        {
            BorderBrush = new SolidColorBrush(Color.Parse("#8A8A8A")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Background = new SolidColorBrush(Color.Parse("#FCFCFC")),
            Padding = new Thickness(12)
        };

        var rootGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("150,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto"),
            ColumnSpacing = 12,
            RowSpacing = 8
        };

        var imageContainer = new Border
        {
            Width = 140,
            Height = 120,
            BorderBrush = new SolidColorBrush(Color.Parse("#B0B0B0")),
            BorderThickness = new Thickness(1),
            Background = new SolidColorBrush(Color.Parse("#EFEFEF"))
        };

        if (ImageHelper.TryLoadBitmap(service.ImagePath, out Bitmap? bitmap) && bitmap is not null)
        {
            imageContainer.Child = new Image
            {
                Source = bitmap,
                Stretch = Stretch.UniformToFill
            };
        }
        else
        {
            imageContainer.Child = new TextBlock
            {
                Text = "Нет изображения",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        var infoPanel = new StackPanel { Spacing = 3 };
        infoPanel.Children.Add(new TextBlock { Text = service.Name, FontWeight = FontWeight.Bold, FontSize = 18 });
        infoPanel.Children.Add(new TextBlock { Text = $"Категория: {service.CategoryName} | Коллекция: {service.CollectionName}" });
        infoPanel.Children.Add(new TextBlock { Text = $"Цена: {service.Price:F2} ₽ | Длительность: {service.DurationMinutes} мин" });
        infoPanel.Children.Add(new TextBlock { Text = $"Мастер: {service.MasterName}" });
        infoPanel.Children.Add(new TextBlock { Text = $"Изменено: {service.LastModifiedAt:dd.MM.yyyy HH:mm}" });
        infoPanel.Children.Add(new TextBlock
        {
            Text = service.Description,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 560
        });

        var actionPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        if (SessionManager.IsAdminOrModerator())
        {
            var editButton = new Button { Content = "Редактировать", Width = 130, Height = 32 };
            editButton.Click += async (_, _) =>
            {
                var window = new AddEditServiceWindow(service.Id);
                var parent = TopLevel.GetTopLevel(this) as Window;
                if (parent is not null)
                {
                    await window.ShowDialog(parent);
                    LoadServices();
                }
            };
            actionPanel.Children.Add(editButton);
        }

        if (SessionManager.IsInRole("User"))
        {
            var bookButton = new Button { Content = "Записаться", Width = 110, Height = 32 };
            bookButton.Click += async (_, _) =>
            {
                var window = new AddAppointmentWindow(service.Id, service.Name);
                var parent = TopLevel.GetTopLevel(this) as Window;
                if (parent is not null)
                {
                    await window.ShowDialog(parent);
                }
            };

            var reviewButton = new Button { Content = "Отзыв", Width = 90, Height = 32 };
            reviewButton.Click += async (_, _) =>
            {
                var masterId = serviceController.GetPrimaryMasterId(service.Id);
                if (!masterId.HasValue)
                {
                    var box = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Для услуги не назначен мастер.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
                    await box.ShowAsync();
                    return;
                }

                var parent = TopLevel.GetTopLevel(this) as Window;
                if (parent is not null)
                {
                    var window = new AddReviewWindow(service.Id, masterId.Value);
                    await window.ShowDialog(parent);
                    openReviewsPageAction();
                }
            };

            var topUpButton = new Button { Content = "Пополнить", Width = 100, Height = 32 };
            topUpButton.Click += async (_, _) =>
            {
                var parent = TopLevel.GetTopLevel(this) as Window;
                if (parent is not null)
                {
                    var window = new TopUpBalanceWindow();
                    await window.ShowDialog(parent);
                    refreshCurrentUserInfoAction();
                }
            };

            actionPanel.Children.Add(bookButton);
            actionPanel.Children.Add(reviewButton);
            actionPanel.Children.Add(topUpButton);
        }

        rootGrid.Children.Add(imageContainer);
        rootGrid.Children.Add(infoPanel);
        Grid.SetColumn(infoPanel, 1);

        rootGrid.Children.Add(actionPanel);
        Grid.SetColumn(actionPanel, 1);
        Grid.SetRow(actionPanel, 1);

        border.Child = rootGrid;
        return border;
    }

    private void OnCustomCategoryClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        selectedCategoryName = selectedCategoryName == "Кастом" ? string.Empty : "Кастом";
        currentPage = 1;
        LoadServices();
    }

    private void OnCosplayCategoryClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        selectedCategoryName = selectedCategoryName == "Косплей" ? string.Empty : "Косплей";
        currentPage = 1;
        LoadServices();
    }

    private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        currentPage = 1;
        LoadServices();
    }

    private void OnCollectionSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        currentPage = 1;
        LoadServices();
    }

    private void OnSortSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        currentPage = 1;
        LoadServices();
    }

    private void OnPrevPageClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (currentPage > 1)
        {
            currentPage--;
            LoadServices();
        }
    }

    private void OnNextPageClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (currentPage < totalPages)
        {
            currentPage++;
            LoadServices();
        }
    }

    private async void OnAddServiceClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var parent = TopLevel.GetTopLevel(this) as Window;
        if (parent is not null)
        {
            var window = new AddEditServiceWindow(null);
            await window.ShowDialog(parent);
            LoadServices();
        }
    }

    private sealed class CollectionFilterItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;

        public override string ToString() => Name;
    }
}





