using System.Windows.Controls;
using shop_pc.viewmodels;

namespace shop_pc.pages
{
    public partial class ReportsPage : UserControl
    {
        public ReportsPage()
        {
            InitializeComponent();
            DataContext = new ReportsViewModel();
        }
    }
}