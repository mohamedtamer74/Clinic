namespace Clinic.Application.Extensions
{
    public static class EnumExtensions
    {
        public static string? GetDisplayName(this Enum value)
        {
            var field = value?.GetType().GetField(value.ToString());
            if (field == null)
                return null;
            var attribute = Attribute.GetCustomAttribute(field, typeof(DisplayAttribute)) as DisplayAttribute;
            return attribute != null ? attribute.Name! : value!.ToString();
        }
    }
}
