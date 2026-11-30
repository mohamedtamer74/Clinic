namespace Clinic.Application.ViewModels;

public class DataTablesResultViewModel
{
    public int Draw { get; set; }
    public int RecordsTotal { get; set; }
    public int RecordsFiltered { get; set; }
    public List<string> Data { get; set; } = [];
}
