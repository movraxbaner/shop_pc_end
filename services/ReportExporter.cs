using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using shop_pc.viewmodels;

namespace shop_pc.services
{
    public static class ReportExporter
    {

        public static void ExportCsv(string path, ReportData r)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Отчёт по продажам");
            sb.AppendLine(r.PeriodTitle);
            sb.AppendLine("Заказов;" + r.OrdersCount);
            sb.AppendLine("Продано, шт.;" + r.ItemsSold);
            sb.AppendLine("Выручка;" + r.Revenue.ToString("F2"));
            sb.AppendLine("Средний чек;" + r.AverageCheck.ToString("F2"));
            sb.AppendLine();

            sb.AppendLine("Дата;Заказов;Продано, шт.;Выручка");
            foreach (SalesDayRow d in r.Days)
            {
                sb.AppendLine(string.Join(";", d.Date.ToString("dd.MM.yyyy"),
                    d.OrdersCount, d.ItemsSold, d.Revenue.ToString("F2")));
            }
            sb.AppendLine();

            sb.AppendLine("Место;Артикул;Название;Продано, шт.;Выручка");
            foreach (TopProductRow t in r.Top)
            {
                sb.AppendLine(string.Join(";", t.Place, Quote(t.Sku), Quote(t.Name),
                    t.Quantity, t.Revenue.ToString("F2")));
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        }

        // PDF: в окне печати выбрать «Microsoft Print to PDF»
        public static bool PrintPdf(ReportData r)
        {
            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true) return false;

            var doc = new FlowDocument
            {
                FontFamily = new FontFamily("Arial"),
                FontSize = 12,
                PagePadding = new Thickness(40),
                PageWidth = dialog.PrintableAreaWidth,
                PageHeight = dialog.PrintableAreaHeight,
                ColumnWidth = dialog.PrintableAreaWidth
            };

            doc.Blocks.Add(Text("IT-Expert. Отчёт по продажам", 18, FontWeights.Bold));
            doc.Blocks.Add(Text(r.PeriodTitle, 12, FontWeights.Normal));
            doc.Blocks.Add(Text("Заказов: " + r.OrdersCount + "\nПродано товаров: " + r.ItemsSold +
                " шт.\nВыручка: " + r.Revenue.ToString("N2") + " ₽\nСредний чек: " +
                r.AverageCheck.ToString("N2") + " ₽", 12, FontWeights.Normal));

            doc.Blocks.Add(Text("Продажи по дням", 14, FontWeights.Bold));
            doc.Blocks.Add(MakeTable(
                new double[] { 2, 1, 1, 2 },
                new[] { "Дата", "Заказов", "Шт.", "Выручка, ₽" },
                r.Days.Select(d => new[] {
                    d.Date.ToString("dd.MM.yyyy"), d.OrdersCount.ToString(),
                    d.ItemsSold.ToString(), d.Revenue.ToString("N2") })));

            doc.Blocks.Add(Text("ТОП-5 товаров", 14, FontWeights.Bold));
            doc.Blocks.Add(MakeTable(
                new double[] { 0.5, 2, 4, 1, 2 },
                new[] { "№", "Артикул", "Название", "Шт.", "Выручка, ₽" },
                r.Top.Select(t => new[] {
                    t.Place.ToString(), t.Sku, t.Name,
                    t.Quantity.ToString(), t.Revenue.ToString("N2") })));

            dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, "Отчёт по продажам");
            return true;
        }

        private static Paragraph Text(string text, double size, FontWeight weight)
        {
            return new Paragraph(new Run(text)) { FontSize = size, FontWeight = weight };
        }

        private static Table MakeTable(double[] widths, string[] header, IEnumerable<string[]> rows)
        {
            var table = new Table { CellSpacing = 0 };
            foreach (double w in widths)
            {
                table.Columns.Add(new TableColumn { Width = new GridLength(w, GridUnitType.Star) });
            }

            var group = new TableRowGroup();
            table.RowGroups.Add(group);
            group.Rows.Add(MakeRow(header, FontWeights.Bold));
            foreach (string[] cells in rows)
            {
                group.Rows.Add(MakeRow(cells, FontWeights.Normal));
            }
            return table;
        }

        private static TableRow MakeRow(string[] cells, FontWeight weight)
        {
            var row = new TableRow { FontWeight = weight };
            foreach (string value in cells)
            {
                row.Cells.Add(new TableCell(new Paragraph(new Run(value ?? "")))
                {
                    Padding = new Thickness(3),
                    BorderBrush = Brushes.LightGray,
                    BorderThickness = new Thickness(0, 0, 0, 1)
                });
            }
            return row;
        }
    }
}