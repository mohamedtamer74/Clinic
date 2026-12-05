namespace Clinic.Domain.Enums;

[Flags]
public enum ClinicPlanModule
{
    None = 0,
    Appointments = 1,
    ClinicalRecords = 2,
    Billing = 4,
    Devices = 8,
    Reports = 16
}
