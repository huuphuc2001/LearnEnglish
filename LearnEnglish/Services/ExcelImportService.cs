using ClosedXML.Excel;
using LearnEnglish.Models;

namespace LearnEnglish.Services;

public static class ExcelImportService
{
    /// <summary>
    /// Sheet 1: cột A = từ tiếng Anh, B = loại từ, C = nghĩa 1, D = nghĩa 2 (tuỳ chọn). Dòng 1 là tiêu đề (bỏ qua).
    /// </summary>
    public static List<PendingWord> ReadPendingWords(string filePath)
    {
        var list = new List<PendingWord>();
        using var workbook = new XLWorkbook(filePath);
        var ws = workbook.Worksheet(1);
        var firstRow = ws.FirstRowUsed()?.RowNumber() ?? 0;
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        if (firstRow == 0)
            return list;

        // Giả định dòng đầu là header
        var start = firstRow + 1;
        for (var r = start; r <= lastRow; r++)
        {
            var eng = CellText(ws.Cell(r, 1));
            if (string.IsNullOrEmpty(eng))
                continue;

            list.Add(new PendingWord
            {
                English = eng,
                PartOfSpeech = CellText(ws.Cell(r, 2)),
                Meaning1 = CellText(ws.Cell(r, 3)),
                Meaning2 = CellText(ws.Cell(r, 4))
            });
        }

        return list;
    }

    private static string CellText(IXLCell cell) =>
        cell.IsEmpty() ? "" : (cell.Value.ToString() ?? "").Trim();
}
