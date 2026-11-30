namespace Clinic.Web.Controllers
{
    public class SpecialtiesController : BaseAjaxController<Specialty, SpecialtyViewModel, SpecialtyFormViewModel>
    {
        public SpecialtiesController(IServiceProvider _serviceProvider, IStringLocalizer<Specialty> localization) : base(_serviceProvider, localization)
        {
        }
    }
}
