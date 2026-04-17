using System.Collections.Generic;

namespace MatheeBookingSystem.Data;

public class ServiceCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public List<Service> Services { get; set; } = new();
}

