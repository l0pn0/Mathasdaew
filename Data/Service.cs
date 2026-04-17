using System;
using System.Collections.Generic;

namespace MatheeBookingSystem.Data;

public class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public int CategoryId { get; set; }
    public int CollectionId { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public DateTime LastModifiedAt { get; set; }

    public ServiceCategory? Category { get; set; }
    public Collection? Collection { get; set; }
    public List<ServiceMaster> ServiceMasters { get; set; } = new();
    public List<Appointment> Appointments { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
}

