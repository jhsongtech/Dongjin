using Dongjin.Classes;
using Dongjin.Table;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Dongjin.Controls
{
	/// <summary>
	/// Interaction logic for ClientControl.xaml
	/// </summary>
	public partial class ClientControl : UserControl
	{
		public Client Client
		{
			get { return (Client)GetValue(ClientProperty); }
			set { SetValue(ClientProperty, value); }
		}

		// Using a DependencyProperty as the backing store for Contact.  This enables animation, styling, binding, etc...
		public static readonly DependencyProperty ClientProperty =
			DependencyProperty.Register("Client", typeof(Client), typeof(ClientControl), new PropertyMetadata(new Client() { ClientCode = 1234, ClientName = "테스트", Phone = "012 345 6789", PercentCode = 0, FinalDepositDate = DateTime.MinValue, FinalRefundDate = DateTime.MinValue, FinalTransactionDate = DateTime.MinValue }, SetText));

		private static void SetText(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			ClientControl control = d as ClientControl;

			if (control != null)
			{
				control.ClientCodeLB.Content = "거래처코드: " + (e.NewValue as Client).ClientCode.ToString();
				control.ClientNameLB.Content = "상호: " + (e.NewValue as Client).ClientName;
				control.PhoneLB.Content = "전화번호: " + (e.NewValue as Client).Phone;
				control.CurrentLeftMoneyLB.Content = "현재미수금: " + GetCurrentLeftMoney((e.NewValue as Client).ClientCode).ToString();
			}
		}

		public ClientControl()
		{
			InitializeComponent();
		}

		// 현재미수금을 구하는 DML 코드
		private static int GetCurrentLeftMoney(int clientCode)
		{
			try
			{
				// 거래처 화면·전표 화면과 같은 기준(가장 최근 원장 행)으로 구한다
				// 예전에는 원장 전체를 거래처마다 읽고, 같은 날 행이 둘이면 다른 행을 골랐다
				return LedgerService.GetLatestBalance(clientCode);

			}
			catch (Exception)
			{
				MessageBox.Show("현재미수금을 불러오는데 실패하였습니다.", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
			}
			return 0;
		}
	}
}
