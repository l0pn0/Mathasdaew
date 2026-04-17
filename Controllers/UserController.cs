using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MatheeBookingSystem.Data;

namespace MatheeBookingSystem.Controllers;

public class UserRoleOption
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class UserController
{
    private readonly AppDbContext dbContext;
    private const decimal maxMoneyValue = 9999999999.99m; // numeric(12,2)

    public UserController(AppDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public List<User> GetUsers()
    {
        return dbContext.Users
            .Include(x => x.Role)
            .OrderBy(x => x.FullName)
            .ToList();
    }

    public User? GetUserById(int userId)
    {
        return dbContext.Users
            .Include(x => x.Role)
            .FirstOrDefault(x => x.Id == userId);
    }

    public List<UserRoleOption> GetManageRoles()
    {
        return dbContext.Roles
            .Where(x => x.Name == "User" || x.Name == "Moderator" || x.Name == "Admin")
            .OrderBy(x => x.Name)
            .Select(x => new UserRoleOption
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
    }

    public (bool success, string message) AddUser(string fullName, string login, string password, string phone, string email, decimal balance, int roleId)
    {
        var prepared = PrepareUserValues(fullName, login, password, phone, email, balance);
        if (!prepared.success)
        {
            return (false, prepared.message);
        }

        if (!TryResolveManageRole(roleId, out _))
        {
            return (false, "Недопустимая роль. Можно создать только User/Moderator/Admin.");
        }

        if (dbContext.Users.Any(x => x.Login == prepared.login))
        {
            return (false, "Логин уже занят.");
        }

        if (!string.IsNullOrWhiteSpace(prepared.email) && dbContext.Users.Any(x => x.Email == prepared.email))
        {
            return (false, "Email уже используется.");
        }

        var user = new User
        {
            FullName = prepared.fullName,
            Login = prepared.login,
            Password = prepared.password,
            Phone = prepared.phone,
            Email = prepared.email,
            Balance = prepared.balance,
            RoleId = roleId
        };

        try
        {
            dbContext.Users.Add(user);
            dbContext.SaveChanges();
            return (true, "Пользователь добавлен.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось добавить пользователя: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось добавить пользователя: {ex.Message}");
        }
    }

    public (bool success, string message) UpdateUser(int userId, string fullName, string login, string? newPassword, string phone, string email, decimal balance, int roleId)
    {
        var user = dbContext.Users
            .Include(x => x.Role)
            .FirstOrDefault(x => x.Id == userId);
        if (user is null)
        {
            return (false, "Пользователь не найден.");
        }

        if (user.Role?.Name == "Admin")
        {
            return (false, "Изменение пользователей с ролью Admin запрещено.");
        }

        var passwordForValidation = string.IsNullOrWhiteSpace(newPassword) ? user.Password : newPassword;
        var prepared = PrepareUserValues(fullName, login, passwordForValidation, phone, email, balance);
        if (!prepared.success)
        {
            return (false, prepared.message);
        }

        if (!TryResolveManageRole(roleId, out _))
        {
            return (false, "Недопустимая роль. Можно назначить только User/Moderator/Admin.");
        }

        if (dbContext.Users.Any(x => x.Login == prepared.login && x.Id != userId))
        {
            return (false, "Логин уже занят.");
        }

        if (!string.IsNullOrWhiteSpace(prepared.email) && dbContext.Users.Any(x => x.Email == prepared.email && x.Id != userId))
        {
            return (false, "Email уже используется.");
        }

        user.FullName = prepared.fullName;
        user.Login = prepared.login;
        user.Phone = prepared.phone;
        user.Email = prepared.email;
        user.Balance = prepared.balance;
        user.RoleId = roleId;

        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            user.Password = prepared.password;
        }

        try
        {
            dbContext.SaveChanges();
            return (true, "Пользователь обновлен.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось обновить пользователя: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось обновить пользователя: {ex.Message}");
        }
    }

    public (bool success, string message) DeleteUser(int userId, int currentUserId)
    {
        if (userId == currentUserId)
        {
            return (false, "Нельзя удалить текущего авторизованного пользователя.");
        }

        var user = dbContext.Users
            .Include(x => x.Role)
            .FirstOrDefault(x => x.Id == userId);
        if (user is null)
        {
            return (false, "Пользователь не найден.");
        }

        if (user.Role?.Name == "Admin")
        {
            return (false, "Удаление пользователей с ролью Admin запрещено.");
        }

        try
        {
            using var transaction = dbContext.Database.BeginTransaction();

            // User-related data.
            var userAppointments = dbContext.Appointments.Where(x => x.UserId == userId).ToList();
            var userReviews = dbContext.Reviews.Where(x => x.UserId == userId).ToList();
            var userTopUps = dbContext.TopUpTransactions.Where(x => x.UserId == userId).ToList();

            if (userAppointments.Count > 0)
            {
                dbContext.Appointments.RemoveRange(userAppointments);
            }

            if (userReviews.Count > 0)
            {
                dbContext.Reviews.RemoveRange(userReviews);
            }

            if (userTopUps.Count > 0)
            {
                dbContext.TopUpTransactions.RemoveRange(userTopUps);
            }

            // If this user has a master profile, remove master-related data as well.
            var master = dbContext.Masters.FirstOrDefault(x => x.UserId == userId);
            if (master is not null)
            {
                var masterAppointments = dbContext.Appointments.Where(x => x.MasterId == master.Id).ToList();
                var masterReviews = dbContext.Reviews.Where(x => x.MasterId == master.Id).ToList();
                var masterServiceLinks = dbContext.ServiceMasters.Where(x => x.MasterId == master.Id).ToList();
                var masterRequests = dbContext.QualificationRequests.Where(x => x.MasterId == master.Id).ToList();

                if (masterAppointments.Count > 0)
                {
                    dbContext.Appointments.RemoveRange(masterAppointments);
                }

                if (masterReviews.Count > 0)
                {
                    dbContext.Reviews.RemoveRange(masterReviews);
                }

                if (masterServiceLinks.Count > 0)
                {
                    dbContext.ServiceMasters.RemoveRange(masterServiceLinks);
                }

                if (masterRequests.Count > 0)
                {
                    dbContext.QualificationRequests.RemoveRange(masterRequests);
                }

                dbContext.Masters.Remove(master);
            }

            dbContext.Users.Remove(user);
            dbContext.SaveChanges();
            transaction.Commit();
            return (true, "Пользователь удален.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось удалить пользователя: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось удалить пользователя: {ex.Message}");
        }
    }

    public (bool success, string message) TopUpBalance(int userId, decimal amount, string cardMask)
    {
        amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

        if (amount <= 0)
        {
            return (false, "Сумма должна быть больше нуля.");
        }

        if (amount > maxMoneyValue)
        {
            return (false, $"Сумма слишком большая. Максимум за одно пополнение: {maxMoneyValue:F2}.");
        }

        var normalizedCardMask = (cardMask ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalizedCardMask))
        {
            return (false, "Укажите маску карты.");
        }

        if (normalizedCardMask.Length > 30)
        {
            return (false, "Маска карты слишком длинная (максимум 30 символов).");
        }

        var user = dbContext.Users.FirstOrDefault(x => x.Id == userId);
        if (user is null)
        {
            return (false, "Пользователь не найден.");
        }

        if (user.Balance > maxMoneyValue - amount)
        {
            return (false, $"Пополнение превысит лимит баланса ({maxMoneyValue:F2}).");
        }

        user.Balance += amount;

        var transaction = new TopUpTransaction
        {
            UserId = userId,
            Amount = amount,
            CardMask = normalizedCardMask,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            dbContext.TopUpTransactions.Add(transaction);
            dbContext.SaveChanges();
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось пополнить баланс: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось пополнить баланс: {ex.Message}");
        }

        return (true, "Баланс пополнен.");
    }

    private static (bool success, string message, string fullName, string login, string password, string phone, string email, decimal balance) PrepareUserValues(
        string fullName,
        string login,
        string password,
        string phone,
        string email,
        decimal balance)
    {
        var normalizedFullName = (fullName ?? string.Empty).Trim();
        var normalizedLogin = (login ?? string.Empty).Trim();
        var normalizedPassword = (password ?? string.Empty).Trim();
        var normalizedPhone = (phone ?? string.Empty).Trim();
        var normalizedEmail = (email ?? string.Empty).Trim();
        var normalizedBalance = decimal.Round(balance, 2, MidpointRounding.AwayFromZero);

        if (string.IsNullOrWhiteSpace(normalizedFullName))
        {
            return (false, "ФИО обязательно.", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (normalizedFullName.Length > 150)
        {
            return (false, "ФИО слишком длинное (максимум 150 символов).", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (string.IsNullOrWhiteSpace(normalizedLogin))
        {
            return (false, "Логин обязателен.", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (normalizedLogin.Length > 80)
        {
            return (false, "Логин слишком длинный (максимум 80 символов).", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (string.IsNullOrWhiteSpace(normalizedPassword))
        {
            return (false, "Пароль обязателен.", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (normalizedPassword.Length > 120)
        {
            return (false, "Пароль слишком длинный (максимум 120 символов).", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (normalizedPhone.Length > 30)
        {
            return (false, "Телефон слишком длинный (максимум 30 символов).", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (normalizedEmail.Length > 120)
        {
            return (false, "Email слишком длинный (максимум 120 символов).", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (normalizedBalance < 0)
        {
            return (false, "Баланс не может быть отрицательным.", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        if (normalizedBalance > maxMoneyValue)
        {
            return (false, $"Баланс слишком большой (максимум {maxMoneyValue:F2}).", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0);
        }

        return (true, string.Empty, normalizedFullName, normalizedLogin, normalizedPassword, normalizedPhone, normalizedEmail, normalizedBalance);
    }

    private bool TryResolveManageRole(int roleId, out Role? role)
    {
        role = dbContext.Roles.FirstOrDefault(x => x.Id == roleId && (x.Name == "User" || x.Name == "Moderator" || x.Name == "Admin"));
        return role is not null;
    }
}
