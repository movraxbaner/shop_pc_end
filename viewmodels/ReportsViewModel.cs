using System;
using System.Data.Entity;
using System.Linq;
using System.Windows.Input;
using shop_pc.db;
using shop_pc.helpers;
using shop_pc.services;

namespace shop_pc.viewmodels
{
    public class ReportsViewModel : ViewModelBase
    {
        private string _selectedPeriod = "Месяц";
        private DateTime? _selectedDate = DateTime.Today;
        private ReportData _report = new ReportData();
        private string _statusMessage = "";

        public ReportsViewModel()
        {
            PeriodOptions = new[] { "День", "Неделя", "Месяц" };
            ExportCsvCommand = new RelayCommand(p => ExportCsv(), p => AuthService.IsAdmin);
            ExportPdfCommand = new RelayCommand(p => ExportPdf(), p => AuthService.IsAdmin);
            Load();
        }

        public string[] PeriodOptions { get; private set; }
        public ICommand ExportCsvCommand { get; private set; }
        public ICommand ExportPdfCommand { get; private set; }

        public string SelectedPeriod
        {
            get { return _selectedPeriod; }
            set { if (SetField(ref _selectedPeriod, value)) Load(); }
        }

        public DateTime? SelectedDate
        {
            get { return _selectedDate; }
            set { if (SetField(ref _selectedDate, value)) Load(); }
        }

        public ReportData Report
        {
            get { return _report; }
            private set { SetField(ref _report, value); }
        }

        public string StatusMessage
        {
            get { return _statusMessage; }
            private set { SetField(ref _statusMessage, value); }
        }

        private void Load()
        {
            if (SelectedDate == null) return;
            StatusMessage = "";

            DateTime date = SelectedDate.Value.Date;
            DateTime dateFrom = date;
            DateTime dateTo = date.AddDays(1);           // конец не включается

            if (SelectedPeriod == "Неделя")
            {
                dateFrom = date.AddDays(-(((int)date.DayOfWeek + 6) % 7));   // понедельник
                dateTo = dateFrom.AddDays(7);
            }
            else if (SelectedPeriod == "Месяц")
            {
                dateFrom = new DateTime(date.Year, date.Month, 1);
                dateTo = dateFrom.AddMonths(1);
            }

            var data = new ReportData
            {
                DateFrom = dateFrom,
                PeriodTitle = "Период: " + dateFrom.ToString("dd.MM.yyyy")
                              + " – " + dateTo.AddDays(-1).ToString("dd.MM.yyyy")
            };

            try
            {
                using (var db = new shop_pcEntities())
                {
                    var orderStats = db.Orders
                        .Where(o => o.Status == "Проведён" && o.OrderDate >= dateFrom && o.OrderDate < dateTo)
                        .GroupBy(o => DbFunctions.TruncateTime(o.OrderDate))
                        .Select(g => new { Day = g.Key, Count = g.Count(), Revenue = g.Sum(o => o.TotalAmount) })
                        .ToList();

                    var sales = from oi in db.OrderItems
                                join o in db.Orders on oi.OrderId equals o.Id
                                join p in db.Products on oi.ProductId equals p.Id
                                where o.Status == "Проведён" && o.OrderDate >= dateFrom && o.OrderDate < dateTo
                                select new { o.OrderDate, oi.ProductId, p.Sku, p.Name, oi.Quantity, oi.UnitPrice };

                    var itemStats = sales
                        .GroupBy(x => DbFunctions.TruncateTime(x.OrderDate))
                        .Select(g => new { Day = g.Key, Qty = g.Sum(x => x.Quantity) })
                        .ToList();

                    var top = sales
                        .GroupBy(x => new { x.ProductId, x.Sku, x.Name })
                        .Select(g => new {
                            g.Key.Sku,
                            g.Key.Name,
                            Qty = g.Sum(x => x.Quantity),
                            Revenue = g.Sum(x => x.Quantity * x.UnitPrice)
                        })
                        .OrderByDescending(x => x.Qty)
                        .Take(5)
                        .ToList();

                    for (DateTime day = dateFrom; day < dateTo; day = day.AddDays(1))
                    {
                        var o = orderStats.FirstOrDefault(x => x.Day == day);
                        var i = itemStats.FirstOrDefault(x => x.Day == day);
                        data.Days.Add(new SalesDayRow
                        {
                            Date = day,
                            OrdersCount = o == null ? 0 : o.Count,
                            ItemsSold = i == null ? 0 : i.Qty,
                            Revenue = o == null ? 0m : o.Revenue
                        });
                    }

                    foreach (var t in top)
                    {
                        data.Top.Add(new TopProductRow
                        {
                            Place = data.Top.Count + 1,
                            Sku = t.Sku,
                            Name = t.Name,
                            Quantity = t.Qty,
                            Revenue = t.Revenue
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                StatusMessage = "Не удалось построить отчёт: " + ex.Message;
                return;
            }

            data.OrdersCount = data.Days.Sum(d => d.OrdersCount);
            data.ItemsSold = data.Days.Sum(d => d.ItemsSold);
            data.Revenue = data.Days.Sum(d => d.Revenue);
            data.AverageCheck = data.OrdersCount > 0 ? data.Revenue / data.OrdersCount : 0m;
            Report = data;
        }

        private void ExportCsv()
        {
            string path = DialogHelper.AskSavePath("CSV (*.csv)|*.csv",
                "report_" + Report.DateFrom.ToString("yyyy-MM-dd") + ".csv");
            if (path == null) return;

            try
            {
                ReportExporter.ExportCsv(path, Report);
                StatusMessage = "Сохранено: " + path;
            }
            catch (Exception ex)
            {
                StatusMessage = "Не удалось сохранить: " + ex.Message;
            }
        }

        private void ExportPdf()
        {
            try
            {
                if (ReportExporter.PrintPdf(Report)) StatusMessage = "Отчёт отправлен на печать";
            }
            catch (Exception ex)
            {
                StatusMessage = "Не удалось напечатать: " + ex.Message;
            }
        }
    }
}