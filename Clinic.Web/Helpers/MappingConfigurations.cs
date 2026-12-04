
namespace Clinic.Web.Helpers
{
    public class MappingConfigurations : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            #region User
            config.NewConfig<User, UserViewModel>().TwoWays();
            config.NewConfig<User, UserFormViewModel>()
                .Map(dest => dest.UserId, src => src.Id)
                .TwoWays();
            config.NewConfig<Role, SelectListItem>()
            .Map(dest => dest.Text, src => src.Name)
             .Map(dest => dest.Value, src => src.Id);
            #endregion

            #region Specialty
            config.NewConfig<Specialty, SpecialtyViewModel>()
                .Map(dest => dest.LastAction, src => src.LastAction).TwoWays();
            config.NewConfig<Specialty, SpecialtyFormViewModel>().TwoWays();
            config.NewConfig<Specialty, SelectListItem>()
                .Map(dest => dest.Text, src => src.Name)
                .Map(dest => dest.Value, src => src.Id);
            #endregion

            config.NewConfig<BillableService, BillableServiceViewModel>();
            config.NewConfig<BillableService, BillableServiceFormViewModel>();
            config.NewConfig<ClinicDevice, DeviceViewModel>();
            config.NewConfig<ClinicDevice, DeviceFormViewModel>();

            #region Doctor
            config.NewConfig<Doctor, DoctorViewModel>()
                .Map(dest => dest.SpecialtyName, src => src.Specialty.Name)
                .Map(dest => dest.Name, src => src.User.Name)
                .Map(dest => dest.LastAction, src => src.LastAction);

            config.NewConfig<Doctor, DoctorDetailsViewModel>()
                .Map(dest => dest.SpecialtyName, src => src.Specialty.Name)
                .Map(dest => dest.Name, src => src.User.Name)
                .Map(dest => dest.UserName, src => src.User.UserName!)
                .Map(dest => dest.PhoneNumber, src => src.User.PhoneNumber ?? string.Empty)
                .Map(dest => dest.LastAction, src => src.LastAction)
                .Map(dest => dest.DoctorSchedules, src => src.Schedules.OrderBy(s => s.DayOfWeek));

            config.NewConfig<Doctor, DoctorFormViewModel>()
                .Map(dest => dest.SelectSpecialty, src => src.SpecialtyId)
                .Map(dest => dest.Name, src => src.User.Name)
                .Map(dest => dest.UserName, src => src.User.UserName!)
                .Map(dest => dest.PhoneNumber, src => src.User.PhoneNumber)
                .Map(dest => dest.DoctorSchedules, src => src.Schedules.OrderBy(s => s.DayOfWeek));

            config.NewConfig<DoctorSchedule, DoctorScheduleFormViewModel>()
                .Map(dest => dest.WeekDay, src => (int)src.DayOfWeek);

            config.NewConfig<DoctorScheduleFormViewModel, DoctorSchedule>()
                .Map(dest => dest.DayOfWeek, src => (DayOfWeek)src.WeekDay)
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.DoctorId)
                .Ignore(dest => dest.Doctor)
                .Ignore(dest => dest.LastAction)
                .Ignore(dest => dest.CreateDate)
                .Ignore(dest => dest.CreatedById)
                .Ignore(dest => dest.CreatedBy)
                .Ignore(dest => dest.ModifiedDate)
                .Ignore(dest => dest.ModifiedUserId)
                .Ignore(dest => dest.ModifiedUser);
            #endregion

            #region Patient
            config.NewConfig<Patient, SelectListItem>()
                .Map(dest => dest.Text, src => src.Name)
                .Map(dest => dest.Value, src => src.Id);

            config.NewConfig<Patient, PatientViewModel>()
                .Map(dest => dest.PhoneNumber, src => src.Contact.PhoneNumber)
                .Map(dest => dest.ContactId, src => src.ContactId)
                .Map(dest => dest.LastAction, src => src.LastAction);

            config.NewConfig<Patient, PatientFormViewModel>()
                .Map(dest => dest.PhoneNumber, src => src.Contact.PhoneNumber);
            config.NewConfig<Patient, PatientDetailsViewModel>()
                .Map(dest => dest.PhoneNumber, src => src.Contact.PhoneNumber)
                .Map(dest => dest.RelatedPatients, src => src.Contact.Patients)
                .Map(dest => dest.Appointments,
                    src => src.Appointments.OrderByDescending(a => a.AppointmentDate))
                .Map(dest => dest.Visits,
                    src => src.Visits.OrderByDescending(v => v.VisitDate));
            config.NewConfig<Patient, PatientSiblingViewModel>();

            config.NewConfig<Appointment, PatientAppointmentItemViewModel>()
                .Map(dest => dest.DoctorName, src => src.Doctor.User.Name)
                .Map(dest => dest.HasVisit, src => src.VisitId.HasValue);

            config.NewConfig<Visit, PatientVisitItemViewModel>()
                .Map(dest => dest.DoctorName, src => src.Doctor.User.Name)
                .Map(dest => dest.PrescriptionItems, src => src.Prescription == null
                    ? new List<PrescriptionItem>()
                    : src.Prescription.Items.OrderBy(item => item.Id).ToList());

            config.NewConfig<PrescriptionItem, PatientPrescriptionItemViewModel>();
            #endregion

            #region Appointment
            config.NewConfig<Appointment, AppointmentViewModel>()
                .Map(dest => dest.PatientName, src => src.Patient.Name)
                .Map(dest => dest.PhoneNumber, src => src.Contact.PhoneNumber)
                .Map(dest => dest.DoctorName, src => src.Doctor.User.Name)
                .Map(dest => dest.LastAction, src => src.LastAction)
                .Map(dest => dest.InvoiceStatus, src => src.Invoice != null ? src.Invoice.Status : (InvoiceStatus?)null)
                .Map(dest => dest.InvoiceId, src => src.Invoice != null ? src.Invoice.Id : (int?)null);
            #endregion

            #region Invoice
            config.NewConfig<Invoice, InvoiceViewModel>()
                .Map(dest => dest.PatientName, src => src.Patient.Name)
                .Map(dest => dest.DoctorName, src => src.Appointment != null ? src.Appointment.Doctor.User.Name :
                    src.DeviceBooking!.Visit != null ? src.DeviceBooking.Visit.Doctor.User.Name : "")
                .Map(dest => dest.DeviceName, src => src.DeviceBooking != null ? src.DeviceBooking.Device.Name : null)
                .Map(dest => dest.DeviceStatus, src => src.DeviceBooking != null ? (DeviceBookingStatus?)src.DeviceBooking.Status : null)
                .Map(dest => dest.CreatedOn, src => src.CreateDate)
                .Map(dest => dest.AppointmentStatus, src => src.Appointment != null ? (AppointmentStatus?)src.Appointment.Status : null)
                .Map(dest => dest.AppointmentDate, src => src.Appointment != null ? src.Appointment.AppointmentDate : src.DeviceBooking!.StartsAt)
                .Map(dest => dest.DoctorId, src => src.Appointment != null ? src.Appointment.DoctorId : 0)
                .Map(dest => dest.CheckInTime, src => src.Appointment != null ? src.Appointment.CheckInTime : null)
                .Map(dest => dest.HasFinancialActivity, src => src.PaidAmount > 0 || src.RefundedAmount > 0 || src.Transactions.Any());
            #endregion
            
            #region Prescription
            config.NewConfig<Prescription, PrescriptionViewModel>()
                .Map(dest => dest.PatientName, src => src.Visit.Patient.Name)
                .Map(dest => dest.DoctorName, src => src.Visit.Doctor.User.Name)
                .Map(dest => dest.VisitDate, src => src.Visit.VisitDate)
                .Map(dest => dest.CreateDate, src => src.CreateDate)
                .Map(dest => dest.LastAction, src => src.LastAction);
            #endregion
        }
    }
}
