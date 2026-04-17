using System.Linq;
using Microsoft.EntityFrameworkCore;
using MatheeBookingSystem.Data;

namespace MatheeBookingSystem.Controllers;

public class AuthController
{
    private readonly AppDbContext dbContext;

    public AuthController(AppDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public User? Login(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        return dbContext.Users
            .Include(x => x.Role)
            .FirstOrDefault(x => x.Login == login && x.Password == password);
    }

    public (bool success, string message) Register(string fullName, string login, string password, string phone, string email)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            return (false, "Заполните обязательные поля.");
        }

        if (dbContext.Users.Any(x => x.Login == login))
        {
            return (false, "Логин уже занят.");
        }

        if (!string.IsNullOrWhiteSpace(email) && dbContext.Users.Any(x => x.Email == email))
        {
            return (false, "Email уже используется.");
        }

        var userRole = dbContext.Roles.FirstOrDefault(x => x.Name == "User");
        if (userRole is null)
        {
            return (false, "В БД отсутствует роль User.");
        }

        var user = new User
        {
            FullName = fullName,
            Login = login,
            Password = password,
            Phone = phone,
            Email = email,
            Balance = 0,
            RoleId = userRole.Id
        };

        dbContext.Users.Add(user);
        dbContext.SaveChanges();
        return (true, "Регистрация выполнена.");
    }
}

