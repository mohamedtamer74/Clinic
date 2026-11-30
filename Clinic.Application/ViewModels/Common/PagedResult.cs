namespace Clinic.Application.ViewModels;

public class PagedListResult<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int FilteredCount { get; set; }
}
