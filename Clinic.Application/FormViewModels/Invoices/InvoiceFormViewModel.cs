using System.ComponentModel.DataAnnotations;
using Clinic.Domain.Enums;
using Clinic.Domain.Interfaces;
using Clinic.Core.Consts;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Clinic.Application.FormViewModels;

public class InvoiceFormViewModel : IEntityDto
{
    public int? Id { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.Name)]
    public int PatientId { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.AppointmentDate)]
    public int AppointmentId { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.ExaminationPrice)]
    [Range(0.00, 100000.00, ErrorMessage = Errors.InvalidPrice)]
    public decimal TotalAmount { get; set; }

    [Display(Name = DisplayNames.Discount)]
    [Range(0.00, 100000.00, ErrorMessage = Errors.InvalidPrice)]
    public decimal? Discount { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [Display(Name = DisplayNames.SelectStatus)]
    public InvoiceStatus Status { get; set; }
    public List<SelectListItem>? SelectStatus { get; set; }
                               
    public List<SelectListItem>? Patients { get; set; }
    public List<SelectListItem>? Appointments { get; set; }
}
