using System.Collections.Generic;

namespace MatheeBookingSystem.Data;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public int RoleId { get; set; }

    public Role? Role { get; set; }
    public Master? MasterProfile { get; set; }
    public List<Appointment> Appointments { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public List<TopUpTransaction> TopUpTransactions { get; set; } = new();
}

