using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MatheeBookingSystem.Data;

namespace MatheeBookingSystem.Controllers;

public class ReviewController
{
    private readonly AppDbContext dbContext;

    public ReviewController(AppDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public List<Review> GetReviews()
    {
        return dbContext.Reviews
            .Include(x => x.User)
            .Include(x => x.Service)
            .Include(x => x.Master)
            .ThenInclude(x => x!.User)
            .OrderByDescending(x => x.CreatedAt)
            .ToList();
    }

    public (bool success, string message) AddReview(int userId, int serviceId, int masterId, int rating, string comment)
    {
        if (rating < 1 || rating > 5)
        {
            return (false, "Оценка должна быть от 1 до 5.");
        }

        var normalizedComment = (comment ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedComment))
        {
            return (false, "Комментарий не должен быть пустым.");
        }

        if (normalizedComment.Length > 1000)
        {
            return (false, "Комментарий слишком длинный (максимум 1000 символов).");
        }

        if (!dbContext.Users.Any(x => x.Id == userId))
        {
            return (false, "Пользователь не найден.");
        }

        if (!dbContext.Services.Any(x => x.Id == serviceId))
        {
            return (false, "Услуга не найдена.");
        }

        if (!dbContext.Masters.Any(x => x.Id == masterId))
        {
            return (false, "Мастер не найден.");
        }

        if (!dbContext.ServiceMasters.Any(x => x.ServiceId == serviceId && x.MasterId == masterId))
        {
            return (false, "Выбранный мастер не привязан к услуге.");
        }

        var review = new Review
        {
            UserId = userId,
            ServiceId = serviceId,
            MasterId = masterId,
            Rating = rating,
            Comment = normalizedComment,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            dbContext.Reviews.Add(review);
            dbContext.SaveChanges();
            return (true, "Отзыв сохранен.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось сохранить отзыв: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось сохранить отзыв: {ex.Message}");
        }
    }
}
