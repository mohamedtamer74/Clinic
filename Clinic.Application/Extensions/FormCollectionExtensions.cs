using System.Globalization;

namespace Clinic.Application.Extensions;

public static class FormCollectionExtensions
{
    public static GetFilteredDto GetFilters(this IFormCollection form)
    {
        var sortColumnIndex = form["order[0][column]"];
        var pageSize = int.Parse(form["length"]!, CultureInfo.InvariantCulture);
        // DataTables sends -1 for All; retain the existing Skip/Take queries.
        var showAll = pageSize == -1;

        return new GetFilteredDto(
                Skip: showAll ? 0 : int.Parse(form["start"]!, CultureInfo.InvariantCulture),
                PageSize: showAll ? int.MaxValue : pageSize,
                SearchValue: form["search[value]"]!,
                SortColumnIndex: sortColumnIndex!,
                SortColumn: form[$"columns[{sortColumnIndex}][name]"]!,
                SortColumnDirection: form["order[0][dir]"]!
            );
    }
}
