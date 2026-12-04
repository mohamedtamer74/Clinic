namespace Clinic.Web.Models;

public record ExportTable(string Title, string FileName, string[] Headers, IReadOnlyList<object?[]> Rows);
