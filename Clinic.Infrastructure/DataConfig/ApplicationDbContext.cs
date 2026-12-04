using Clinic.Core.Consts;
using Clinic.Domain.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Clinic.Infrastructure.DataConfig;

public class ApplicationDbContext : IdentityDbContext<User, Role, int>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Logs
    public DbSet<ExcptionLog> ExcptionLogs { get; set; }
    public DbSet<RequestLog> RequestLogs { get; set; }

    // Clinic
    public DbSet<ClinicBookingSettings> ClinicBookingSettings { get; set; }
    public DbSet<ClinicBookingForceOperation> ClinicBookingForceOperations { get; set; }
    public DbSet<ClinicDevice> ClinicDevices { get; set; }
    public DbSet<DeviceBooking> DeviceBookings { get; set; }
    public DbSet<BillableService> BillableServices { get; set; }
    public DbSet<DeviceSessionLine> DeviceSessionLines { get; set; }
    public DbSet<Patient> Patients { get; set; }
    public DbSet<Specialty> Specialties { get; set; }
    public DbSet<Doctor> Doctors { get; set; }
    public DbSet<DoctorSchedule> DoctorSchedules { get; set; }
    public DbSet<DoctorLeave> DoctorLeaves { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<Visit> Visits { get; set; }
    public DbSet<FollowUp> FollowUps { get; set; }
    public DbSet<Prescription> Prescriptions { get; set; }
    public DbSet<PrescriptionItem> PrescriptionItems { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<InvoiceTransaction> InvoiceTransactions { get; set; }
    public DbSet<Contact> Contacts { get; set; }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Appointment>().Where(e => e.State == EntityState.Modified))
            entry.Entity.Version = Guid.NewGuid();
        foreach (var entry in ChangeTracker.Entries<Invoice>().Where(e => e.State == EntityState.Modified))
            entry.Entity.Version = Guid.NewGuid();
        foreach (var entry in ChangeTracker.Entries<ClinicDevice>().Where(e => e.State == EntityState.Modified))
            entry.Entity.Version = Guid.NewGuid();
        foreach (var entry in ChangeTracker.Entries<DeviceBooking>().Where(e => e.State == EntityState.Modified))
            entry.Entity.Version = Guid.NewGuid();
        foreach (var entry in ChangeTracker.Entries<BillableService>().Where(e => e.State == EntityState.Modified))
            entry.Entity.Version = Guid.NewGuid();
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Identity table names
        builder.Entity<Role>(entity => entity.ToTable("Roles"));
        builder.Entity<User>(entity => entity.ToTable("Users"));
        builder.Entity<IdentityUserRole<int>>(entity => entity.ToTable("UserRoles"));
        builder.Entity<IdentityUserClaim<int>>(entity => entity.ToTable("UserClaims"));
        builder.Entity<IdentityRoleClaim<int>>(entity => entity.ToTable("RoleClaims"));
        builder.Entity<IdentityUserLogin<int>>(entity => entity.ToTable("UserLogins"));
        builder.Entity<IdentityUserToken<int>>(entity => entity.ToTable("UserTokens"));

        // Apply all Fluent API configurations from Clinic.Domain
        builder.ApplyConfigurationsFromAssembly(typeof(PatientConfiguration).Assembly);

        // Configure relationships for CreatedBy and ModifiedUser in EntityBase
        builder.Entity<User>()
            .HasOne(u => u.ModifiedUser)
            .WithMany()
            .HasForeignKey(u => u.ModifiedUserId)
            .OnDelete(DeleteBehavior.NoAction);

        ApplySoftDeleteQueryFilters(builder);
    }

    private void ApplySoftDeleteQueryFilters(ModelBuilder builder)
    {
        builder.Model.GetEntityTypes()
            .Where(entityType => typeof(EntityBase).IsAssignableFrom(entityType.ClrType))
            .ToList()
            .ForEach(entityType =>
            {
                builder.Entity(entityType.ClrType)
                    .HasIndex(nameof(EntityBase.LastAction));

                builder.Entity(entityType.ClrType)
                    .HasQueryFilter(ConvertSoftDeleteFilterExpression(entityType.ClrType));
            });

        builder.Entity<User>()
            .HasQueryFilter(u => u.LastAction != LastActionName.Delete);
    }

    private LambdaExpression ConvertSoftDeleteFilterExpression(Type type)
    {
        var parameter = Expression.Parameter(type, "e");
        var lastAction = Expression.Property(parameter, nameof(EntityBase.LastAction));
        var deletedValue = Expression.Constant(LastActionName.Delete);
        var isNotDeleted = Expression.NotEqual(lastAction, deletedValue);

        return Expression.Lambda(isNotDeleted, parameter);
    }
}
