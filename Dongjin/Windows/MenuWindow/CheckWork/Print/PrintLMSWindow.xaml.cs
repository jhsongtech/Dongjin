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
    /// Interaction logic for PrintLMSWindow.xaml
    /// </summary>
    public partial class PrintLMSWindow : Window
    {
        public PrintLMSWindow(DataGrid DG)
        {
            InitializeComponent();

            // 원래 화면 표와 연결하지 않고 지금 내용을 복사한다.
            // 예전에는 미리보기를 연 채 다른 과를 조회하면 인쇄물 내용이 바뀌었다.
            DGPrint.ItemsSource = DG.Items.Cast<object>().ToList();
        }

        private void BtnPrint_Click(object sender, RoutedEventArgs e)
        {
            // 한 쪽을 넘는 표도 줄 단위로 나눠 모두 인쇄한다 (예전에는 첫 쪽 아래가 잘려 빠졌다)
            PagedPrint.Print(SPcontents, "미수금현황");
            this.Close();
        }
    }
}
