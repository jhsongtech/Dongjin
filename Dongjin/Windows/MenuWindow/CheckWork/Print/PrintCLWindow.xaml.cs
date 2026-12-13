using Dongjin.Classes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Dongjin.Windows.MenuWindow.CheckWork.Print
{
    /// <summary>
    /// Interaction logic for PrintCLWindow.xaml
    /// </summary>
    public partial class PrintCLWindow : Window
    {
        private DataGrid _DG;
        private string _sumSell;
        private string _sumRefund;
        private string _sumDeposit;

        public PrintCLWindow(DataGrid DG, string sumSell, string sumRefund, string sumDeposit)
        {
            InitializeComponent();

            _DG = DG;
            _sumSell = sumSell;
            _sumRefund = sumRefund;
            _sumDeposit = sumDeposit;

            SetDataGrid();
            SetDetails();
        }

        private void SetDataGrid()
        {
            // 원래 화면 표와 연결하지 않고 지금 내용을 복사한다.
            // 예전에는 미리보기를 연 채 다른 거래처·과를 조회하면 인쇄물 내용이 바뀌고 합계는 예전 값이 남았다.
            DGPrint.ItemsSource = _DG.Items.Cast<object>().ToList();
        }

        private void SetDetails()
        {
            SumSellLB.Content = _sumSell;
            SumRefundLB.Content = _sumRefund;
            SumDepositLB.Content = _sumDeposit;
        }

        private void BtnPrint_Click(object sender, RoutedEventArgs e)
        {
            // 한 쪽을 넘는 표도 줄 단위로 나눠 모두 인쇄한다 (예전에는 첫 쪽 아래가 잘려 빠졌다)
            PagedPrint.Print(SPcontents, "거래처원장");
            this.Close();
        }
    }
}
