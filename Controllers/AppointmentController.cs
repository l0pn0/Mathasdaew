using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MatheeBookingSystem.Data;

namespace MatheeBookingSystem.Controllers;

public class AppointmentController
{
    private readonly AppDbContext dbContext;

    public AppointmentController(AppDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public List<Master> GetMastersForService(int serviceId)
    {
        return dbContext.ServiceMasters
            .Include(x => x.Master)
            .ThenInclude(x => x!.User)
            .Where(x => x.ServiceId == serviceId)
            .Select(x => x.Master!)
            .Distinct()
            .ToList();
    }

    public (bool success, string message, int queueNumber) AddAppointment(int userId, int serviceId, int masterId, DateTime appointmentDate)
    {
        var appointmentLocal = NormalizeToLocal(appointmentDate);
        if (appointmentLocal <= DateTime.Now)
        {
            return (false, "Дата и время должны быть в будущем.", 0);
        }

        var user = dbContext.Users.FirstOrDefault(x => x.Id == userId);
        if (user is null)
        {
            return (false, "Пользователь не найден.", 0);
        }

        var service = dbContext.Services.FirstOrDefault(x => x.Id == serviceId);
        if (service is null)
        {
            return (false, "Услуга не найдена.", 0);
        }

        if (user.Balance < service.Price)
        {
            return (false, $"Недостаточно средств. Стоимость услуги: {service.Price:F2} ₽.", 0);
        }

        var appointmentUtc = appointmentLocal.ToUniversalTime();
        var dayStartLocal = appointmentLocal.Date;
        var dayEndLocal = dayStartLocal.AddDays(1);
        var dayStartUtc = dayStartLocal.ToUniversalTime();
        var dayEndUtc = dayEndLocal.ToUniversalTime();

        var maxQueue = dbContext.Appointments
            .Where(x => x.MasterId == masterId && x.AppointmentDate >= dayStartUtc && x.AppointmentDate < dayEndUtc)
            .Select(x => (int?)x.QueueNumber)
            .Max() ?? 0;

        var nextQueue = maxQueue + 1;

        var appointment = new Appointment
        {
            UserId = userId,
            ServiceId = serviceId,
            MasterId = masterId,
            AppointmentDate = appointmentUtc,
            QueueNumber = nextQueue,
            Status = "Создана",
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            using var transaction = dbContext.Database.BeginTransaction();
            user.Balance -= service.Price;
            dbContext.Appointments.Add(appointment);
            dbContext.SaveChanges();
            transaction.Commit();
            return (true, "Запись создана. Средства списаны с баланса.", nextQueue);
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось создать запись: {details}", 0);
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось создать запись: {ex.Message}", 0);
        }
    }

    public List<Appointment> GetAppointmentsForCurrentSession()
    {
        var query = dbContext.Appointments
            .Include(x => x.Service)
            .Include(x => x.User)
            .Include(x => x.Master)
            .ThenInclude(x => x!.User)
            .OrderByDescending(x => x.AppointmentDate)
            .AsQueryable();

        return query.ToList();
    }

    public (bool success, string message) CompleteAppointmentByMaster(int appointmentId, int masterId)
    {
        var appointment = dbContext.Appointments.FirstOrDefault(x => x.Id == appointmentId && x.MasterId == masterId);
        if (appointment is null)
        {
            return (false, "Запись не найдена.");
        }

        if (appointment.Status.StartsWith("Отменена", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Нельзя завершить отмененную запись.");
        }

        if (appointment.Status.StartsWith("Завершена", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Запись уже завершена.");
        }

        appointment.Status = "Завершена";

        try
        {
            dbContext.SaveChanges();
            return (true, "Запись завершена.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось завершить запись: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось завершить запись: {ex.Message}");
        }
    }

    public (bool success, string message) CancelAppointmentByMaster(int appointmentId, int masterId)
    {
        var appointment = dbContext.Appointments
            .Include(x => x.Service)
            .Include(x => x.User)
            .FirstOrDefault(x => x.Id == appointmentId && x.MasterId == masterId);

        if (appointment is null)
        {
            return (false, "Запись не найдена.");
        }

        if (appointment.Status.StartsWith("Отменена", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Запись уже отменена.");
        }

        if (appointment.Status.StartsWith("Завершена", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Нельзя отменить завершенную запись.");
        }

        var user = appointment.User;
        var service = appointment.Service;
        if (user is null || service is null)
        {
            return (false, "Не удалось выполнить возврат: отсутствуют данные пользователя или услуги.");
        }

        try
        {
            using var transaction = dbContext.Database.BeginTransaction();

            user.Balance += service.Price;
            appointment.Status = "Отменена (возврат выполнен)";

            dbContext.SaveChanges();
            transaction.Commit();

            return (true, $"Запись отменена. Клиенту возвращено {service.Price:F2} ₽.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось отменить запись: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось отменить запись: {ex.Message}");
        }
    }

    private static DateTime NormalizeToLocal(DateTime value)
    {
        if (value.Kind == DateTimeKind.Local)
        {
            return value;
        }

        if (value.Kind == DateTimeKind.Utc)
        {
            return value.ToLocalTime();
        }

        return DateTime.SpecifyKind(value, DateTimeKind.Local);
    }
}
