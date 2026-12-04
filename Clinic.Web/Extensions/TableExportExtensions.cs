using System.Globalization;
using System.IO.Compression;
using System.Xml;

namespace Clinic.Web.Extensions;

public static class TableExportExtensions
{
    private const string SpreadsheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static IActionResult ExportTable(this Controller controller, string format, ExportTable table)
    {
        controller.Response.Headers.CacheControl = "no-store";
        return format switch
        {
            "pdf" => controller.View("~/Views/Shared/PrintExport.cshtml", table),
            "xlsx" => controller.File(CreateWorkbook(table),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{table.FileName}.xlsx"),
            _ => controller.BadRequest()
        };
    }

    private static byte[] CreateWorkbook(ExportTable table)
    {
        using var output = new MemoryStream();
        using (var package = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WritePart(package, "[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                    <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                    <Default Extension="xml" ContentType="application/xml"/>
                    <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                    <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                    <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
                </Types>
                """);
            WritePart(package, "_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                    <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            WritePart(package, "xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                    <sheets><sheet name="Clinic" sheetId="1" r:id="rId1"/></sheets>
                </workbook>
                """);
            WritePart(package, "xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                    <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                    <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
                </Relationships>
                """);
            WritePart(package, "xl/styles.xml", """
                <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                    <numFmts count="1"><numFmt numFmtId="164" formatCode="yyyy-mm-dd hh:mm"/></numFmts>
                    <fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><color rgb="FFFFFFFF"/><name val="Calibri"/></font></fonts>
                    <fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF29455F"/><bgColor indexed="64"/></patternFill></fill></fills>
                    <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
                    <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
                    <cellXfs count="4">
                        <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
                        <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1"/>
                        <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
                        <xf numFmtId="4" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
                    </cellXfs>
                    <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
                </styleSheet>
                """);
            using var sheet = XmlWriter.Create(package.CreateEntry("xl/worksheets/sheet1.xml").Open(),
                new XmlWriterSettings { CloseOutput = true });
            WriteWorksheet(sheet, table);
        }
        return output.ToArray();
    }

    private static void WritePart(ZipArchive package, string path, string content)
    {
        using var writer = new StreamWriter(package.CreateEntry(path).Open());
        writer.Write(content);
    }

    private static void WriteWorksheet(XmlWriter sheet, ExportTable table)
    {
        sheet.WriteStartElement("worksheet", SpreadsheetNamespace);
        sheet.WriteStartElement("sheetViews");
        sheet.WriteStartElement("sheetView");
        sheet.WriteAttributeString("workbookViewId", "0");
        if (CultureInfo.CurrentCulture.TextInfo.IsRightToLeft)
            sheet.WriteAttributeString("rightToLeft", "1");
        sheet.WriteStartElement("pane");
        sheet.WriteAttributeString("ySplit", "1");
        sheet.WriteAttributeString("topLeftCell", "A2");
        sheet.WriteAttributeString("activePane", "bottomLeft");
        sheet.WriteAttributeString("state", "frozen");
        sheet.WriteEndElement();
        sheet.WriteEndElement();
        sheet.WriteEndElement();
        sheet.WriteStartElement("cols");
        sheet.WriteStartElement("col");
        sheet.WriteAttributeString("min", "1");
        sheet.WriteAttributeString("max", table.Headers.Length.ToString(CultureInfo.InvariantCulture));
        sheet.WriteAttributeString("width", "25");
        sheet.WriteAttributeString("customWidth", "1");
        sheet.WriteEndElement();
        sheet.WriteEndElement();
        sheet.WriteStartElement("sheetData");
        WriteRow(sheet, table.Headers, isHeader: true);
        foreach (var row in table.Rows)
            WriteRow(sheet, row, isHeader: false);
        sheet.WriteEndElement();
        sheet.WriteEndElement();
    }

    private static void WriteRow(XmlWriter sheet, IReadOnlyList<object?> row, bool isHeader)
    {
        sheet.WriteStartElement("row");
        foreach (var value in row)
        {
            sheet.WriteStartElement("c");
            switch (value)
            {
                case DateTime date when date >= new DateTime(1900, 3, 1):
                    sheet.WriteAttributeString("s", "2");
                    sheet.WriteElementString("v", date.ToOADate().ToString(CultureInfo.InvariantCulture));
                    break;
                case decimal amount:
                    sheet.WriteAttributeString("s", "3");
                    sheet.WriteElementString("v", amount.ToString(CultureInfo.InvariantCulture));
                    break;
                case int number:
                    sheet.WriteElementString("v", number.ToString(CultureInfo.InvariantCulture));
                    break;
                case null:
                    break;
                default:
                    if (isHeader)
                        sheet.WriteAttributeString("s", "1");
                    sheet.WriteAttributeString("t", "inlineStr");
                    sheet.WriteStartElement("is");
                    sheet.WriteStartElement("t");
                    sheet.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                    var text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
                    foreach (var rune in text.EnumerateRunes())
                    {
                        if (rune.Value > char.MaxValue || XmlConvert.IsXmlChar((char)rune.Value))
                            sheet.WriteString(rune.ToString());
                    }
                    sheet.WriteEndElement();
                    sheet.WriteEndElement();
                    break;
            }
            sheet.WriteEndElement();
        }
        sheet.WriteEndElement();
    }
}
