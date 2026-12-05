using Clinic.Core.Consts;
using Clinic.Application.Services;
using Clinic.Domain.Configurations;
using Clinic.Domain.Interfaces;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Clinic.Infrastructure.DataConfig;

public class ApplicationDbContext : IdentityDbContext<User, Role, int>
{
    private const string ClinicFilter = "ClinicScope";
    private readonly IClinicDataScope? _scope;
    private int? AccountClinicId => _scope is null ? ClinicTenant.LegacyClinicId : _scope.ClinicId;
    private int PatientClinicId => AccountClinicId.GetValueOrDefault();

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IClinicDataScope? scope = null)
        : base(options)
    {
        _scope = scope;
    }

    // Logs
    public DbSet<ExcptionLog> ExcptionLogs { get; set; }
    public DbSet<RequestLog> RequestLogs { get; set; }

    // Clinic
    public DbSet<ClinicTenant> ClinicTenants { get; set; }
    public DbSet<ClinicCreationRequest> ClinicCreationRequests { get; set; }
    public DbSet<ClinicSubscriptionPlan> ClinicSubscriptionPlans { get; set; }
    public DbSet<ClinicSubscriptionPlanRevision> ClinicSubscriptionPlanRevisions { get; set; }
    public DbSet<ClinicSubscription> ClinicSubscriptions { get; set; }
    public DbSet<ClinicOwnerInvitation> ClinicOwnerInvitations { get; set; }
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

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyClinicOwnership();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    internal void SetClinicOnNewRecord(object entity)
    {
        if (entity is IClinicOwnedData { ClinicId: 0 } record)
            record.ClinicId = PatientClinicId;
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyClinicOwnership();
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
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyClinicOwnership()
    {
        foreach (var entry in ChangeTracker.Entries<IClinicOwnedData>())
        {
            if (entry.State is EntityState.Unchanged or EntityState.Detached)
                continue;

            var clinicId = entry.Property(e => e.ClinicId);
            if (PatientClinicId <= 0 || clinicId.CurrentValue != PatientClinicId ||
                (entry.State != EntityState.Added && clinicId.OriginalValue != PatientClinicId))
                throw new InvalidOperationException("The record belongs to a different clinic scope.");
        }

        foreach (var entry in ChangeTracker.Entries<User>())
        {
            if (entry.State is EntityState.Unchanged or EntityState.Detached)
                continue;

            var clinicId = entry.Property(e => e.ClinicId);
            if (entry.State == EntityState.Added && clinicId.CurrentValue is null)
                clinicId.CurrentValue = AccountClinicId;

            if (AccountClinicId == 0 || clinicId.CurrentValue != AccountClinicId ||
                (entry.State != EntityState.Added && clinicId.OriginalValue != AccountClinicId))
                throw new InvalidOperationException("The account belongs to a different clinic scope.");
        }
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

        builder.Entity<Patient>().HasQueryFilter(ClinicFilter, p => p.ClinicId == PatientClinicId);
        builder.Entity<Patient>().Property(p => p.ClinicId).IsConcurrencyToken();
        builder.Entity<Contact>().HasQueryFilter(ClinicFilter, c => c.ClinicId == PatientClinicId);
        builder.Entity<Contact>().HasOne<ClinicTenant>().WithMany().HasForeignKey(c => c.ClinicId).OnDelete(DeleteBehavior.NoAction);
        ApplyBookingScope<Appointment>(builder);
        ApplyBookingScope<Doctor>(builder);
        ApplyBookingScope<Specialty>(builder);
        builder.Entity<DoctorSchedule>().HasQueryFilter(ClinicFilter, schedule => schedule.Doctor.ClinicId == PatientClinicId);
        builder.Entity<DoctorLeave>().HasQueryFilter(ClinicFilter, leave => leave.Doctor.ClinicId == PatientClinicId);
        builder.Entity<Invoice>().HasQueryFilter(ClinicFilter, invoice =>
            invoice.Patient.ClinicId == PatientClinicId &&
            (invoice.AppointmentId != null
                ? invoice.Appointment!.ClinicId == PatientClinicId
                : PatientClinicId == ClinicTenant.LegacyClinicId));
        builder.Entity<InvoiceTransaction>().HasQueryFilter(ClinicFilter, transaction =>
            transaction.Invoice.Patient.ClinicId == PatientClinicId &&
            (transaction.Invoice.AppointmentId != null
                ? transaction.Invoice.Appointment!.ClinicId == PatientClinicId
                : PatientClinicId == ClinicTenant.LegacyClinicId));
        builder.Entity<Visit>().HasQueryFilter(ClinicFilter, visit => visit.Appointment.ClinicId == PatientClinicId &&
            visit.Patient.ClinicId == PatientClinicId && visit.Doctor.ClinicId == PatientClinicId);
        builder.Entity<Prescription>().HasQueryFilter(ClinicFilter, prescription =>
            prescription.Visit.Appointment.ClinicId == PatientClinicId);
        builder.Entity<PrescriptionItem>().HasQueryFilter(ClinicFilter, item =>
            item.Prescription.Visit.Appointment.ClinicId == PatientClinicId);
        builder.Entity<FollowUp>().HasQueryFilter(ClinicFilter, followUp =>
            followUp.Visit.Appointment.ClinicId == PatientClinicId);

        var users = builder.Entity<User>();
        users.Property(u => u.ClinicId).IsConcurrencyToken();
        users.HasQueryFilter(ClinicFilter, u => u.ClinicId == AccountClinicId);
        users.HasOne<ClinicTenant>().WithMany().HasForeignKey(u => u.ClinicId).OnDelete(DeleteBehavior.NoAction);
        users.HasIndex(u => u.NormalizedUserName).IsUnique(false).HasFilter(null);
        users.HasIndex(u => new { u.ClinicId, u.NormalizedUserName }).IsUnique()
            .HasFilter("[ClinicId] IS NOT NULL AND [NormalizedUserName] IS NOT NULL");
        users.HasIndex(u => u.NormalizedUserName, "PlatformUserNameIndex").IsUnique()
            .HasFilter("[ClinicId] IS NULL AND [NormalizedUserName] IS NOT NULL");
        users.HasIndex(u => new { u.ClinicId, u.NormalizedEmail });
    }

    private void ApplyBookingScope<TEntity>(ModelBuilder builder) where TEntity : class, IClinicOwnedData
    {
        var entity = builder.Entity<TEntity>();
        entity.HasQueryFilter(ClinicFilter, record => record.ClinicId == PatientClinicId);
        entity.Property(record => record.ClinicId).IsConcurrencyToken();
        entity.HasOne<ClinicTenant>().WithMany().HasForeignKey(record => record.ClinicId).OnDelete(DeleteBehavior.NoAction);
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
                    .HasQueryFilter(SoftDeleteQueryExtensions.FilterName, ConvertSoftDeleteFilterExpression(entityType.ClrType));
            });

        builder.Entity<User>()
            .HasQueryFilter(SoftDeleteQueryExtensions.FilterName, u => u.LastAction != LastActionName.Delete);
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
