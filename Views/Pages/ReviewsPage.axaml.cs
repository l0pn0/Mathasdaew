using System.Linq;
using Avalonia.Controls;
using MatheeBookingSystem.Controllers;

namespace MatheeBookingSystem.Views.Pages;

public partial class ReviewsPage : UserControl
{
    public ReviewsPage()
    {
        InitializeComponent();
        var controller = new ReviewController(App.DbContext);

        reviewsGrid.ItemsSource = controller.GetReviews().Select(x => new
        {
            x.Id,
            Клиент = x.User!.FullName,
            Услуга = x.Service!.Name,
            Мастер = x.Master!.User!.FullName,
            x.Rating,
            x.Comment,
            x.CreatedAt
        }).ToList();
    }
}

