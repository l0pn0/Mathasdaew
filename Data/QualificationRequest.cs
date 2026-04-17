using System;

namespace MatheeBookingSystem.Data;

public class QualificationRequest
{
    public int Id { get; set; }
    public int MasterId { get; set; }
    public string RequestText { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Master? Master { get; set; }
}

