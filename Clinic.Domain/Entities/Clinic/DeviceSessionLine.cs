namespace Clinic.Domain.Entities;

public sealed class DeviceSessionLine
{
    public int Id { get; set; }
    public int DeviceBookingId { get; set; }
    public int BillableServiceId { get; set; }
    public BillableService BillableService { get; set; } = null!;
    public string ServiceName { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
