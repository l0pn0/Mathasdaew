using System;

namespace MatheeBookingSystem.Data;

public class Appointment
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ServiceId { get; set; }
    public int MasterId { get; set; }
    public DateTime AppointmentDate { get; set; }
    public int QueueNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public User? User { get; set; }
    public Service? Service { get; set; }
    public Master? Master { get; set; }
}

