namespace Clinic.Application.ViewModels;

public class LeavesOffcanvasViewModel
{
    public int DoctorId { get; set; }
    public IList<DoctorLeaveItemViewModel> Leaves { get; set; } = [];
}

public class DoctorLeaveItemViewModel
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
}
