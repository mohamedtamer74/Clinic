namespace Clinic.Domain.Entities
{
    public class Role : IdentityRole<int>
    {
        public string LastAction { get; set; } = null!;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? ModifiedDate { get; set; }
    }
}
