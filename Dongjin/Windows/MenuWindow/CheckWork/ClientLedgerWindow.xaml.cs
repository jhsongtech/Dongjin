using Dongjin.Classes;
using Dongjin.Table;
using Dongjin.Windows.MenuWindow.CheckWork.Print;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Dongjin.Windows.MenuWindow.CheckWork
{
	/// <summary>
	/// Interaction logic for ClientLedgerWindow.xaml
	/// </summary>
	public partial class ClientLedgerWindow : Window
	{
		private int _clientCode;
		private DateTime _targetDateTime;
		private DateTime _MonthFirstDateTime;
		private List<ClientLedgerDatagrid> _clientLedgerData;
		private int _sumSell;
		private int _sumRefund;
		private int _sumDeposit;

		public ClientLedgerWindow()
		{
			InitializeComponent();

			YearTB.Focus();
		}

		private void YearTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void MonthTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void DayTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void ClientCodeTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void YearTB_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape && YearTB.Text == "")
			{
				Close();
			}
			if (e.Key == Key.Escape && YearTB.Text != "")
			{
				YearTB.Text = "";
			}

			if (e.Key == Key.Enter)
			{
				DateInput.FillYear(YearTB);
				MonthTB.Focus();
			}
		}

		private void MonthTB_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape && MonthTB.Text == "")
			{
				YearTB.Text = "";
				YearTB.Focus();
			}
			if (e.Key == Key.Escape && MonthTB.Text != "")
			{
				MonthTB.Text = "";
			}

			if (e.Key == Key.Enter)
			{
				DateInput.FillMonth(MonthTB);
				DayTB.Focus();
			}
		}

		private void DayTB_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape && DayTB.Text == "")
			{
				MonthTB.Text = "";
				MonthTB.Focus();
			}
			if (e.Key == Key.Escape && DayTB.Text != "")
			{
				DayTB.Text = "";
			}

			if (e.Key == Key.Enter)
			{
				DateInput.FillDay(DayTB);
				ClientCodeTB.Focus();
			}
		}

		class ClientLedgerDatagrid
		{
			public DateTime TransactionDate { get; set; }
			public int PrevLeftMoney { get; set; }
			public int TodaySellMoney { get; set; }
			public int TodayRefundMoney { get; set; }
			public int TodayDepositMoney { get; set; }
			public int CurrentLeftMoney { get; set; }
		}

		private void ClientCodeTB_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				DayTB.Text = ClientCodeTB.Text = ClientNameTB.Text = "";
				DayTB.Focus();
			}

			if (e.Key == Key.Enter && int.TryParse(ClientCodeTB.Text, out _clientCode))
			{
				if (!SetTargetDateTime())
				{
					YearTB.Text = MonthTB.Text = DayTB.Text = ClientCodeTB.Text = ClientNameTB.Text = "";
					YearTB.Focus();
					return;
				}

				if (!IsOnDBByClientCode(_clientCode))
				{
					// 예전에는 아무 반응이 없어 왜 조회가 안 되는지 알 수 없었다
					MessageBox.Show("거래처 DB에 등록되어 있지 않은 거래처코드입니다.", "거래처 없음", MessageBoxButton.OK, MessageBoxImage.Warning);
					ClientCodeTB.Text = "";
					return;
				}

				try
				{
					DB.Conn.CreateTable<ClientLedger>();

					// 날짜순 (지난 날짜를 나중에 입력해도 순서대로 보이게)
					List<ClientLedger> clientLedgers = LedgerService.GetRows(_clientCode).Where(cl =>
					cl.TransactionDate >= _MonthFirstDateTime &&
					cl.TransactionDate <= _targetDateTime).ToList();

					_clientLedgerData = new List<ClientLedgerDatagrid>();
					_sumSell = 0;
					_sumRefund = 0;
					_sumDeposit = 0;
					foreach (ClientLedger cl in clientLedgers)
					{
						var input = new ClientLedgerDatagrid();
						input.TransactionDate = cl.TransactionDate;
						input.TodaySellMoney = cl.TodaySellMoney;
						input.TodayRefundMoney = cl.TodayRefundMoney;
						input.TodayDepositMoney = cl.TodayDepositMoney;
						input.CurrentLeftMoney = cl.CurrentLeftMoney;
						input.PrevLeftMoney = input.CurrentLeftMoney - input.TodaySellMoney 
							+ input.TodayRefundMoney + input.TodayDepositMoney;

						_sumSell += input.TodaySellMoney;
						_sumRefund += input.TodayRefundMoney;
						_sumDeposit += input.TodayDepositMoney;

						_clientLedgerData.Add(input);
					}

					SumSellLB.Content = String.Format("{0:#,0}", _sumSell);
					SumRefundLB.Content = String.Format("{0:#,0}", _sumRefund);
					SumDepositLB.Content = String.Format("{0:#,0}", _sumDeposit);

					DG.ItemsSource = null;
					DG.ItemsSource = _clientLedgerData;

					// 이번 달 거래가 없으면 표가 비어 현재 미수를 알 수 없었다
					if (_clientLedgerData.Count == 0)
					{
						int balance = LedgerService.GetBalanceAsOf(_clientCode, _targetDateTime);
						MessageBox.Show($"{_MonthFirstDateTime:yy/MM/dd} ~ {_targetDateTime:yy/MM/dd} 기간에 거래가 없습니다.\n이 날짜 기준 미수: {balance:#,0}원",
							"거래 없음", MessageBoxButton.OK, MessageBoxImage.Information);
					}

					ProgressTB.Focus();
				}
				catch (Exception ex)
				{
					System.Diagnostics.Debug.WriteLine(ex.ToString());
					MessageBox.Show("거래처 원장을 불러오는데 실패하였습니다.", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				}
			}
		}

		private bool SetTargetDateTime()
		{
			if (!DateInput.TryMake(YearTB.Text, MonthTB.Text, DayTB.Text, out _targetDateTime))
			{
				MessageBox.Show("올바른 날짜를 입력하세요.", "날짜 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				return false;
			}
			_MonthFirstDateTime = new DateTime(_targetDateTime.Year, _targetDateTime.Month, 1);
			return true;
		}

		private bool IsOnDBByClientCode(int clientCode)
		{
			try
			{
				DB.Conn.CreateTable<Client>();

				Client client = DB.Conn.Table<Client>().ToList().Where(cl => cl.ClientCode == clientCode).FirstOrDefault();
				if (client != null)
				{
					ClientNameTB.Text = client.ClientName;
					return true;
				}
				else
					return false;
			}
			catch (Exception)
			{

			}

			return false;
		}

		private void ProgressTB_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape || (e.Key == Key.Enter && (ProgressTB.Text != "E" && ProgressTB.Text != "e")))
			{
				DG.ItemsSource = null;
				SumSellLB.Content = SumRefundLB.Content = SumDepositLB.Content = "0";
				ClientCodeTB.Text = ClientNameTB.Text = "";
				ClientCodeTB.Focus();
			}
			
			if (e.Key == Key.Enter && (ProgressTB.Text == "E" || ProgressTB.Text == "e"))
			{
				Close();
			}
		}

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
			if (e.Key == Key.F5)
				new PrintCLWindow(DG, SumSellLB.Content.ToString(), SumRefundLB.Content.ToString(), SumDepositLB.Content.ToString()).Show();
			
			return;
        }
    }
}
