using System;
using System.Threading.Tasks;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Microsoft.EntityFrameworkCore;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using MatheeBookingSystem.Helpers;
using MatheeBookingSystem.Views.Pages;
using MatheeBookingSystem.Views.Windows;

namespace MatheeBookingSystem;

public partial class MainWindow : Window
{
    private bool isClosingConfirmed;

    public MainWindow()
    {
        InitializeComponent();  
        Closing += OnMainWindowClosing;
        TryEnsureDatabase();
        LoadLogo();
        OpenLoginPage();
    }

    private void TryEnsureDatabase()
    {
        try
        {
            App.DbContext.Database.EnsureCreated();
        }
        catch
        {
            // Ignore here to allow UI start even if DB server is unavailable.
        }
    }

    private void LoadLogo()
    {
        const string logoPath = "Assets/Images/logo.png";
        if (ImageHelper.TryLoadBitmap(logoPath, out var bitmap) && bitmap is not null)
        {
            logoImage.Source = bitmap;
            logoImage.IsVisible = true;
            logoFallbackText.IsVisible = false;
            return;
        }

        logoImage.IsVisible = false;
        logoFallbackText.IsVisible = true;
    }

    private void OpenLoginPage()
    {
        SetNavigationVisibility(false);
        currentUserInfoText.Text = "Не авторизован";

        var loginPage = new LoginPage();
        loginPage.LoginSucceeded += OnLoginSucceeded;
        loginPage.RegisterRequested += OpenRegisterPage;
        mainContentControl.Content = loginPage;
    }

    private void OpenRegisterPage()
    {
        var registerPage = new RegisterPage();
        registerPage.BackRequested += OpenLoginPage;
        registerPage.RegisterCompleted += OpenLoginPage;
        mainContentControl.Content = registerPage;
    }

    private void OnLoginSucceeded()
    {
        RefreshCurrentUserInfo();
        SetNavigationVisibility(true);
        ShowServicesPage();
    }

    private void RefreshCurrentUserInfo()
    {
        if (SessionManager.CurrentUser is null)
        {
            currentUserInfoText.Text = "Не авторизован";
            return;
        }

        var user = App.DbContext.Users.Include(x => x.Role).FirstOrDefault(x => x.Id == SessionManager.CurrentUser.Id);
        if (user is not null)
        {
            SessionManager.SetCurrentUser(user);
        }

        currentUserInfoText.Text = $"{SessionManager.CurrentUser?.FullName}\nРоль: {SessionManager.CurrentUser?.Role?.Name}\nБаланс: {SessionManager.CurrentUser?.Balance:F2} ₽";
    }

    private void SetNavigationVisibility(bool isVisible)
    {
        servicesNavButton.IsVisible = isVisible;
        appointmentsNavButton.IsVisible = isVisible;
        topUpNavButton.IsVisible = isVisible && SessionManager.IsInRole("User");
        usersNavButton.IsVisible = isVisible && SessionManager.IsInRole("Admin");
        mastersNavButton.IsVisible = isVisible && (SessionManager.IsInRole("Admin") || SessionManager.IsInRole("Moderator") || SessionManager.IsInRole("Master"));
        reviewsNavButton.IsVisible = isVisible;
        logoutNavButton.IsVisible = isVisible;
    }

    private void ShowServicesPage()
    {
        var page = new ServicesPage(RefreshCurrentUserInfo, ShowReviewsPage);
        mainContentControl.Content = page;
    }

    private void ShowUsersPage()
    {
        mainContentControl.Content = new UsersPage();
    }

    private void ShowMastersPage()
    {
        mainContentControl.Content = new MastersPage();
    }

    private void ShowReviewsPage()
    {
        mainContentControl.Content = new ReviewsPage();
    }

    private void ShowAppointmentsPage()
    {
        mainContentControl.Content = new AppointmentsPage();
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        BeginMoveDrag(e);
    }

    private async void OnCloseButtonClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        await ConfirmAndCloseAsync();
    }

    private void OnMinimizeButtonClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnServicesNavClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ShowServicesPage();
    }

    private void OnUsersNavClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ShowUsersPage();
    }

    private void OnMastersNavClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ShowMastersPage();
    }

    private void OnReviewsNavClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ShowReviewsPage();
    }

    private void OnAppointmentsNavClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ShowAppointmentsPage();
    }

    private async void OnTopUpNavClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var topUpWindow = new TopUpBalanceWindow();
        await topUpWindow.ShowDialog(this);
        RefreshCurrentUserInfo();
    }

    private void OnLogoutNavClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        SessionManager.Logout();
        OpenLoginPage();
    }

    private async void OnMainWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (isClosingConfirmed)
        {
            return;
        }

        e.Cancel = true;
        await ConfirmAndCloseAsync();
    }

    private async Task ConfirmAndCloseAsync()
    {
        var box = MessageBoxManager.GetMessageBoxStandard("Подтверждение", "Закрыть приложение?", ButtonEnum.YesNo, MsBox.Avalonia.Enums.Icon.Question);
        var result = await box.ShowAsync();
        if (result == ButtonResult.Yes)
        {
            isClosingConfirmed = true;
            Close();
        }
    }
}
