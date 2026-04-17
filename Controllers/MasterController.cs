using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MatheeBookingSystem.Data;

namespace MatheeBookingSystem.Controllers;

public class MasterUserOption
{
    public int UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
}

public class MasterController
{
    private readonly AppDbContext dbContext;

    private static readonly HashSet<string> validQualificationLevels = new(StringComparer.Ordinal)
    {
        "Junior",
        "Middle",
        "Middle+",
        "Senior",
        "Lead"
    };

    public MasterController(AppDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public List<Master> GetMasters()
    {
        return dbContext.Masters
            .Include(x => x.User)
            .ThenInclude(x => x!.Role)
            .OrderBy(x => x.User!.FullName)
            .ToList();
    }

    public Master? GetMasterById(int masterId)
    {
        return dbContext.Masters
            .Include(x => x.User)
            .ThenInclude(x => x!.Role)
            .FirstOrDefault(x => x.Id == masterId);
    }

    public List<MasterUserOption> GetUserOptionsForMaster(int? includeUserId = null)
    {
        return dbContext.Users
            .Include(x => x.Role)
            .Where(x => x.Role != null && x.Role.Name != "Admin")
            .Where(x => !dbContext.Masters.Any(m => m.UserId == x.Id) || (includeUserId.HasValue && x.Id == includeUserId.Value))
            .OrderBy(x => x.FullName)
            .Select(x => new MasterUserOption
            {
                UserId = x.Id,
                DisplayName = $"{x.FullName} ({x.Login})"
            })
            .ToList();
    }

    public Master? GetByUserId(int userId)
    {
        return dbContext.Masters.Include(x => x.User).FirstOrDefault(x => x.UserId == userId);
    }

    public (bool success, string message) AddMaster(int userId, string qualificationLevel, int experienceYears, string specialty)
    {
        var prepared = ValidateMasterInput(qualificationLevel, experienceYears, specialty);
        if (!prepared.success)
        {
            return (false, prepared.message);
        }

        var user = dbContext.Users.Include(x => x.Role).FirstOrDefault(x => x.Id == userId);
        if (user is null)
        {
            return (false, "Пользователь не найден.");
        }

        if (user.Role?.Name == "Admin")
        {
            return (false, "Нельзя назначить Admin мастером.");
        }

        if (dbContext.Masters.Any(x => x.UserId == userId))
        {
            return (false, "У выбранного пользователя уже есть профиль мастера.");
        }

        if (!TryGetRoleId("Master", out var masterRoleId))
        {
            return (false, "Роль Master не найдена в БД.");
        }

        var master = new Master
        {
            UserId = userId,
            QualificationLevel = prepared.level,
            ExperienceYears = prepared.experienceYears,
            Specialty = prepared.specialty
        };

        try
        {
            user.RoleId = masterRoleId;
            dbContext.Masters.Add(master);
            dbContext.SaveChanges();
            return (true, "Мастер добавлен.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось добавить мастера: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось добавить мастера: {ex.Message}");
        }
    }

    public (bool success, string message) UpdateMaster(int masterId, int userId, string qualificationLevel, int experienceYears, string specialty)
    {
        var prepared = ValidateMasterInput(qualificationLevel, experienceYears, specialty);
        if (!prepared.success)
        {
            return (false, prepared.message);
        }

        var master = dbContext.Masters
            .Include(x => x.User)
            .ThenInclude(x => x!.Role)
            .FirstOrDefault(x => x.Id == masterId);

        if (master is null)
        {
            return (false, "Мастер не найден.");
        }

        var targetUser = dbContext.Users.Include(x => x.Role).FirstOrDefault(x => x.Id == userId);
        if (targetUser is null)
        {
            return (false, "Пользователь не найден.");
        }

        if (targetUser.Role?.Name == "Admin")
        {
            return (false, "Нельзя назначить Admin мастером.");
        }

        var existingForUser = dbContext.Masters.FirstOrDefault(x => x.UserId == userId && x.Id != masterId);
        if (existingForUser is not null)
        {
            return (false, "У выбранного пользователя уже есть профиль мастера.");
        }

        if (!TryGetRoleId("Master", out var masterRoleId))
        {
            return (false, "Роль Master не найдена в БД.");
        }

        var oldUserId = master.UserId;

        master.UserId = userId;
        master.QualificationLevel = prepared.level;
        master.ExperienceYears = prepared.experienceYears;
        master.Specialty = prepared.specialty;

        try
        {
            targetUser.RoleId = masterRoleId;

            if (oldUserId != userId)
            {
                var oldUser = dbContext.Users.Include(x => x.Role).FirstOrDefault(x => x.Id == oldUserId);
                if (oldUser is not null && oldUser.Role?.Name == "Master" && TryGetRoleId("User", out var userRoleId))
                {
                    oldUser.RoleId = userRoleId;
                }
            }

            dbContext.SaveChanges();
            return (true, "Данные мастера обновлены.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось обновить мастера: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось обновить мастера: {ex.Message}");
        }
    }

    public (bool success, string message) DeleteMaster(int masterId)
    {
        var master = dbContext.Masters
            .Include(x => x.User)
            .ThenInclude(x => x!.Role)
            .FirstOrDefault(x => x.Id == masterId);

        if (master is null)
        {
            return (false, "Мастер не найден.");
        }

        try
        {
            using var transaction = dbContext.Database.BeginTransaction();

            var appointments = dbContext.Appointments.Where(x => x.MasterId == masterId).ToList();
            var reviews = dbContext.Reviews.Where(x => x.MasterId == masterId).ToList();
            var serviceLinks = dbContext.ServiceMasters.Where(x => x.MasterId == masterId).ToList();
            var requests = dbContext.QualificationRequests.Where(x => x.MasterId == masterId).ToList();

            if (appointments.Count > 0)
            {
                dbContext.Appointments.RemoveRange(appointments);
            }

            if (reviews.Count > 0)
            {
                dbContext.Reviews.RemoveRange(reviews);
            }

            if (serviceLinks.Count > 0)
            {
                dbContext.ServiceMasters.RemoveRange(serviceLinks);
            }

            if (requests.Count > 0)
            {
                dbContext.QualificationRequests.RemoveRange(requests);
            }

            dbContext.Masters.Remove(master);

            if (master.User is not null && master.User.Role?.Name == "Master" && TryGetRoleId("User", out var userRoleId))
            {
                master.User.RoleId = userRoleId;
            }

            dbContext.SaveChanges();
            transaction.Commit();

            return (true, "Мастер удален.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось удалить мастера: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось удалить мастера: {ex.Message}");
        }
    }

    public (bool success, string message) SendQualificationRequest(int masterId, string requestText)
    {
        if (string.IsNullOrWhiteSpace(requestText))
        {
            return (false, "Введите текст заявки.");
        }

        if (!dbContext.Masters.Any(x => x.Id == masterId))
        {
            return (false, "Мастер не найден.");
        }

        var request = new QualificationRequest
        {
            MasterId = masterId,
            RequestText = requestText.Trim(),
            Status = "На рассмотрении",
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            dbContext.QualificationRequests.Add(request);
            dbContext.SaveChanges();
            return (true, "Заявка отправлена.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось отправить заявку: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось отправить заявку: {ex.Message}");
        }
    }

    public List<QualificationRequest> GetQualificationRequests()
    {
        return dbContext.QualificationRequests
            .Include(x => x.Master)
            .ThenInclude(x => x!.User)
            .OrderByDescending(x => x.CreatedAt)
            .ToList();
    }

    public (bool success, string message) ApproveQualificationRequest(int requestId, string newQualificationLevel)
    {
        var prepared = ValidateMasterInput(newQualificationLevel, 0, "tmp", isApprovalOnly: true);
        if (!prepared.success)
        {
            return (false, prepared.message);
        }

        var request = dbContext.QualificationRequests
            .Include(x => x.Master)
            .ThenInclude(x => x!.User)
            .FirstOrDefault(x => x.Id == requestId);

        if (request is null)
        {
            return (false, "Заявка не найдена.");
        }

        if (request.Master is null)
        {
            return (false, "Профиль мастера не найден.");
        }

        request.Master.QualificationLevel = prepared.level;
        request.Status = "Одобрено";

        try
        {
            dbContext.SaveChanges();
            return (true, "Квалификация мастера обновлена, заявка одобрена.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось одобрить заявку: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось одобрить заявку: {ex.Message}");
        }
    }

    public (bool success, string message) RejectQualificationRequest(int requestId)
    {
        var request = dbContext.QualificationRequests.FirstOrDefault(x => x.Id == requestId);
        if (request is null)
        {
            return (false, "Заявка не найдена.");
        }

        request.Status = "Отклонено";

        try
        {
            dbContext.SaveChanges();
            return (true, "Заявка отклонена.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось отклонить заявку: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось отклонить заявку: {ex.Message}");
        }
    }

    private (bool success, string message, string level, int experienceYears, string specialty) ValidateMasterInput(
        string qualificationLevel,
        int experienceYears,
        string specialty,
        bool isApprovalOnly = false)
    {
        var level = (qualificationLevel ?? string.Empty).Trim();
        if (!validQualificationLevels.Contains(level))
        {
            return (false, "Недопустимый уровень квалификации.", string.Empty, 0, string.Empty);
        }

        if (isApprovalOnly)
        {
            return (true, string.Empty, level, experienceYears, specialty);
        }

        var normalizedSpecialty = (specialty ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedSpecialty))
        {
            return (false, "Специализация обязательна.", string.Empty, 0, string.Empty);
        }

        if (normalizedSpecialty.Length > 200)
        {
            return (false, "Специализация слишком длинная (максимум 200 символов).", string.Empty, 0, string.Empty);
        }

        if (experienceYears < 0 || experienceYears > 80)
        {
            return (false, "Стаж должен быть в диапазоне от 0 до 80 лет.", string.Empty, 0, string.Empty);
        }

        return (true, string.Empty, level, experienceYears, normalizedSpecialty);
    }

    private bool TryGetRoleId(string roleName, out int roleId)
    {
        var role = dbContext.Roles.FirstOrDefault(x => x.Name == roleName);
        if (role is null)
        {
            roleId = 0;
            return false;
        }

        roleId = role.Id;
        return true;
    }
}
