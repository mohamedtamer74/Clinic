using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Clinic.Web.Models;

public sealed class DeviceFormModel
{
    public int? Id { get; set; }
    public Guid Version { get; set; }
    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;
}

public sealed class DeviceReservationModel
{
    [Range(1, int.MaxValue)]
    public int DeviceId { get; set; }
    public int? PatientId { get; set; }
    public int? VisitId { get; set; }
    [Required]
    public DateOnly? Date { get; set; }
    [Required]
    [Range(0, 1410)]
    public int? Start { get; set; }
    [Required, Range(30, 1440)]
    public int? End { get; set; }
    public string? PatientName { get; set; }
    public List<SelectListItem> Patients { get; set; } = [];
    public List<SelectListItem> Devices { get; set; } = [];
}

public sealed record DeviceCalendarModel(DateOnly Date, int? DeviceId, List<ClinicDevice> Devices, List<DeviceBooking> Bookings);

public sealed class DeviceCompletionModel
{
    public int Id { get; set; }
    public Guid Version { get; set; }
    [Range(1, 1440)]
    public int? ActualMinutes { get; set; }
    public List<DeviceServiceLineModel> Services { get; set; } = [];
    [BindNever] public DeviceBooking? Booking { get; set; }
    [BindNever] public List<BillableService> Catalog { get; set; } = [];
}

public sealed class DeviceServiceLineModel
{
    [Range(1, int.MaxValue)]
    public int ServiceId { get; set; }
    [Range(1, 10000)]
    public int Quantity { get; set; } = 1;
}

public sealed record DeviceServiceLineEditor(string Key, DeviceServiceLineModel Line, List<BillableService> Catalog);
