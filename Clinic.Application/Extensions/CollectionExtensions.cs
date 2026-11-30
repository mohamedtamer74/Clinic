namespace Clinic.Application.Extensions
{
    public static class CollectionExtensions
    {
        public static bool IsNullOrEmpty<T>(this List<T>? list)
        {
            return list == null || !list.Any();
        }
        public static bool IsNullOrEmpty<T>(this IEnumerable<T>? collection)
        {
            return collection == null || !collection.Any();
        }
    }
}
