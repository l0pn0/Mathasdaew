using System.Collections.Generic;

namespace MatheeBookingSystem.Data;

public class Master
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string QualificationLevel { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public string Specialty { get; set; } = string.Empty;

    public User? User { get; set; }
    public List<ServiceMaster> ServiceMasters { get; set; } = new();
    public List<Appointment> Appointments { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public List<QualificationRequest> QualificationRequests { get; set; } = new();
}

