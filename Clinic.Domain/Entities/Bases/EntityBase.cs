using Clinic.Core.Consts;
using Clinic.Domain.Interfaces;
using System.ComponentModel.DataAnnotations;


namespace Clinic.Domain.Bases;

public class EntityBase : IEntity
{
    [Key]
    public int Id { get; set; }
    public string LastAction { get; set; } = null!;

    public int? CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public DateTime CreateDate { get; set; }

    public int? ModifiedUserId { get; set; }
    public User? ModifiedUser { get; set; }
    public DateTime? ModifiedDate { get; set; }

    public void SetDeleted(int? currentUser)
    {
        if (currentUser != null && currentUser != 0)
            ModifiedUserId = currentUser;
        LastAction = LastActionName.Delete;
        ModifiedDate = DateTime.UtcNow;
    }
    public void SetLastUpdatedOn(int? currentUser)
    {
        if (currentUser != null && currentUser != 0)
            ModifiedUserId = currentUser;
        LastAction = LastActionName.Update;
        ModifiedDate = DateTime.UtcNow;
    }
    public void SetCreatedOn(int? currentUser)
    {
        if (currentUser != null && currentUser != 0)
            CreatedById = currentUser;
        CreateDate = DateTime.UtcNow;
        LastAction = LastActionName.Insert;
    }
}
