using System.Data;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace HotelComplexApp.Services;

public static class ExportService
{
    private static readonly CultureInfo Ru = new("ru-RU");

    public static void ToCsv(DataTable table, string path)
    {
        using var writer = new StreamWriter(path, false, new UTF8Encoding(true));

        writer.WriteLine(string.Join(";",
            table.Columns.Cast<DataColumn>().Select(c => Escape(c.ColumnName))));

        foreach (DataRow row in table.Rows)
            writer.WriteLine(string.Join(";", row.ItemArray.Select(v => Escape(Format(v)))));
    }

    // ---------------- Excel (.xlsx) без сторонних библиотек ----------------

    private const string MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

    public static void ToXlsx(DataTable table, string path, string sheetName = "Документ")
    {
        if (File.Exists(path)) File.Delete(path);

        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);

        AddText(zip, "[Content_Types].xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
            "</Types>");

        AddText(zip, "_rels/.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            $"<Relationships xmlns=\"{PkgRelNs}\">" +
            $"<Relationship Id=\"rId1\" Type=\"{RelNs}/officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "</Relationships>");

        AddText(zip, "xl/workbook.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            $"<workbook xmlns=\"{MainNs}\" xmlns:r=\"{RelNs}\">" +
            $"<sheets><sheet name=\"{SafeSheetName(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
            "</workbook>");

        AddText(zip, "xl/_rels/workbook.xml.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            $"<Relationships xmlns=\"{PkgRelNs}\">" +
            $"<Relationship Id=\"rId1\" Type=\"{RelNs}/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            $"<Relationship Id=\"rId2\" Type=\"{RelNs}/styles\" Target=\"styles.xml\"/>" +
            "</Relationships>");

        // Стили: 0 - обычный, 1 - заголовок, 2 - дата, 3 - число с двумя знаками
        AddText(zip, "xl/styles.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            $"<styleSheet xmlns=\"{MainNs}\">" +
            "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
            "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill>" +
            "<fill><patternFill patternType=\"gray125\"/></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFE6DACF\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
            "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"4\">" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +
            "<xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "<xf numFmtId=\"4\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "</cellXfs>" +
            "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
            "</styleSheet>");

        var entry = zip.CreateEntry("xl/worksheets/sheet1.xml");
        using var stream = entry.Open();
        using var xml = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });

        xml.WriteStartDocument(true);
        xml.WriteStartElement("worksheet", MainNs);

        // Первая строка (заголовок) закреплена
        xml.WriteStartElement("sheetViews");
        xml.WriteStartElement("sheetView");
        xml.WriteAttributeString("workbookViewId", "0");
        xml.WriteStartElement("pane");
        xml.WriteAttributeString("ySplit", "1");
        xml.WriteAttributeString("topLeftCell", "A2");
        xml.WriteAttributeString("activePane", "bottomLeft");
        xml.WriteAttributeString("state", "frozen");
        xml.WriteEndElement();   // pane
        xml.WriteEndElement();   // sheetView
        xml.WriteEndElement();   // sheetViews

        // Ширина столбцов по содержимому (первые 200 строк)
        xml.WriteStartElement("cols");
        for (int c = 0; c < table.Columns.Count; c++)
        {
            int longest = table.Columns[c].ColumnName.Length;
            for (int r = 0; r < Math.Min(table.Rows.Count, 200); r++)
                longest = Math.Max(longest, Format(table.Rows[r][c]).Length);

            xml.WriteStartElement("col");
            xml.WriteAttributeString("min", (c + 1).ToString(CultureInfo.InvariantCulture));
            xml.WriteAttributeString("max", (c + 1).ToString(CultureInfo.InvariantCulture));
            xml.WriteAttributeString("width", Math.Min(60, Math.Max(10, longest + 2)).ToString(CultureInfo.InvariantCulture));
            xml.WriteAttributeString("customWidth", "1");
            xml.WriteEndElement();
        }
        xml.WriteEndElement();   // cols

        xml.WriteStartElement("sheetData");

        xml.WriteStartElement("row");
        xml.WriteAttributeString("r", "1");
        for (int c = 0; c < table.Columns.Count; c++)
            WriteText(xml, CellRef(c, 1), table.Columns[c].ColumnName, 1);
        xml.WriteEndElement();

        for (int r = 0; r < table.Rows.Count; r++)
        {
            int rowNumber = r + 2;
            xml.WriteStartElement("row");
            xml.WriteAttributeString("r", rowNumber.ToString(CultureInfo.InvariantCulture));

            for (int c = 0; c < table.Columns.Count; c++)
            {
                object value = table.Rows[r][c];
                string cell = CellRef(c, rowNumber);

                switch (value)
                {
                    case DBNull:
                        break;
                    case DateTime dt:
                        WriteNumber(xml, cell, dt.ToOADate(), 2);
                        break;
                    case DateOnly d:
                        WriteNumber(xml, cell, d.ToDateTime(TimeOnly.MinValue).ToOADate(), 2);
                        break;
                    case decimal m:
                        WriteNumber(xml, cell, (double)m, 3);
                        break;
                    case double or float:
                        WriteNumber(xml, cell, Convert.ToDouble(value), 3);
                        break;
                    case byte or short or int or long:
                        WriteNumber(xml, cell, Convert.ToDouble(value), 0);
                        break;
                    case bool b:
                        xml.WriteStartElement("c");
                        xml.WriteAttributeString("r", cell);
                        xml.WriteAttributeString("t", "b");
                        xml.WriteElementString("v", b ? "1" : "0");
                        xml.WriteEndElement();
                        break;
                    default:
                        WriteText(xml, cell, Format(value), 0);
                        break;
                }
            }

            xml.WriteEndElement();   // row
        }

        xml.WriteEndElement();   // sheetData
        xml.WriteEndElement();   // worksheet
        xml.WriteEndDocument();
    }

    private static void AddText(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static void WriteText(XmlWriter xml, string cell, string text, int style)
    {
        xml.WriteStartElement("c");
        xml.WriteAttributeString("r", cell);
        xml.WriteAttributeString("t", "inlineStr");
        if (style != 0) xml.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
        xml.WriteStartElement("is");
        xml.WriteStartElement("t");
        xml.WriteAttributeString("xml", "space", null, "preserve");
        xml.WriteString(CleanXml(text));
        xml.WriteEndElement();   // t
        xml.WriteEndElement();   // is
        xml.WriteEndElement();   // c
    }

    private static void WriteNumber(XmlWriter xml, string cell, double number, int style)
    {
        xml.WriteStartElement("c");
        xml.WriteAttributeString("r", cell);
        if (style != 0) xml.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
        xml.WriteElementString("v", number.ToString("R", CultureInfo.InvariantCulture));
        xml.WriteEndElement();
    }

    // A1, B1, ..., Z1, AA1 ...
    private static string CellRef(int column, int row)
    {
        string letters = "";
        for (int n = column + 1; n > 0; n = (n - 1) / 26)
            letters = (char)('A' + (n - 1) % 26) + letters;
        return letters + row.ToString(CultureInfo.InvariantCulture);
    }

    // В XML нельзя управляющие символы
    private static string CleanXml(string text)
        => new string(text.Where(ch => ch == '\t' || ch == '\n' || ch == '\r' || ch >= ' ').ToArray());

    // Имя листа: до 31 символа, без символов []:*?/\
    private static string SafeSheetName(string name)
    {
        var cleaned = new string(name.Where(ch => "[]:*?/\\".IndexOf(ch) < 0).ToArray()).Trim();
        if (cleaned.Length == 0) cleaned = "Лист1";
        return CleanXml(cleaned.Length > 31 ? cleaned[..31] : cleaned)
            .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }

    private static string Format(object? value) => value switch
    {
        null => "",
        DBNull => "",
        DateTime dt => dt.TimeOfDay == TimeSpan.Zero ? dt.ToString("dd.MM.yyyy") : dt.ToString("dd.MM.yyyy HH:mm"),
        DateOnly d => d.ToString("dd.MM.yyyy"),
        decimal m => m.ToString(Ru),
        double x => x.ToString(Ru),
        float f => f.ToString(Ru),
        bool b => b ? "Да" : "Нет",
        _ => Convert.ToString(value, Ru) ?? ""
    };

    private static string Escape(string s)
    {
        if (s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0)
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }
}
