using System;
using System.Collections.Generic;

namespace shop_pc.viewmodels
{
    public class SalesDayRow
    {
        public DateTime Date { get; set; }
        public int OrdersCount { get; set; }
        public int ItemsSold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class TopProductRow
    {
        public int Place { get; set; }
        public string Sku { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
    }

    public class ReportData
    {
        public string PeriodTitle { get; set; }
        public DateTime DateFrom { get; set; }
        public int OrdersCount { get; set; }
        public int ItemsSold { get; set; }
        public decimal Revenue { get; set; }
        public decimal AverageCheck { get; set; }
        public List<SalesDayRow> Days { get; set; } = new List<SalesDayRow>();
        public List<TopProductRow> Top { get; set; } = new List<TopProductRow>();
    }
}