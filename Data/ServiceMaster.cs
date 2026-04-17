namespace MatheeBookingSystem.Data;

public class ServiceMaster
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public int MasterId { get; set; }

    public Service? Service { get; set; }
    public Master? Master { get; set; }
}

