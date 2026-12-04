namespace Clinic.Domain.Entities
{
    public class Role : IdentityRole<int>
    {
        public string LastAction { get; set; } = null!;
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
        public DateTime? ModifiedDate { get; set; }
    }
}
