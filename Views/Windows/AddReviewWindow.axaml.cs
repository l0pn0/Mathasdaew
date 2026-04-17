using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Controllers;
using MatheeBookingSystem.Helpers;

namespace MatheeBookingSystem.Views.Windows;

public partial class AddReviewWindow : Window
{
    private readonly int serviceId;
    private readonly int masterId;
    private readonly ReviewController reviewController;

    public AddReviewWindow() : this(0, 0)
    {
    }

    public AddReviewWindow(int serviceId, int masterId)
    {
        InitializeComponent();
        this.serviceId = serviceId;
        this.masterId = masterId;
        reviewController = new ReviewController(App.DbContext);

        ratingComboBox.Items.Add(1);
        ratingComboBox.Items.Add(2);
        ratingComboBox.Items.Add(3);
        ratingComboBox.Items.Add(4);
        ratingComboBox.Items.Add(5);
        ratingComboBox.SelectedIndex = 4;
    }

    private async void OnSaveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (SessionManager.CurrentUser is null)
        {
            return;
        }

        if (ratingComboBox.SelectedItem is not int rating)
        {
            var fail = MessageBoxManager.GetMessageBoxStandard("Ошибка", "Выберите оценку.", ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Error);
            await fail.ShowAsync();
            return;
        }

        var result = reviewController.AddReview(SessionManager.CurrentUser.Id, serviceId, masterId, rating, commentTextBox.Text ?? string.Empty);
        var box = MessageBoxManager.GetMessageBoxStandard(result.success ? "Успех" : "Ошибка", result.message, ButtonEnum.Ok, result.success ? MsBox.Avalonia.Enums.Icon.Success : MsBox.Avalonia.Enums.Icon.Error);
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
}



