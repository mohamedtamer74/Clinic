namespace Clinic.Domain.Entities;

public class FollowUp : EntityBase
{
    public int AllowedDays { get; set; }

    // Navigation
    public int VisitId { get; set; }
    public Visit Visit { get; set; } = null!;
}
