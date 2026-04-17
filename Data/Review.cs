using System;

namespace MatheeBookingSystem.Data;

public class Review
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ServiceId { get; set; }
    public int MasterId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public User? User { get; set; }
    public Service? Service { get; set; }
    public Master? Master { get; set; }
}

