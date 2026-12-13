using Dongjin.Classes;
using Dongjin.Table;
using Dongjin.Windows.MenuWindow.BaseWork;
using Dongjin.Windows.MenuWindow.DailyWork.Hint;
using Dongjin.Windows.MenuWindow.DailyWork.Print;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Dongjin.Windows.MenuWindow.DailyWork
{
	/// <summary>
	/// Interaction logic for TransactionWindow.xaml
	/// </summary>
	public partial class TransactionWindow : Window
	{
		private int choice;
		private Client foundClient;
		private int appendChoice;
		private int productCount;
		private Product productObject;
		// DB에 등록된 기본 할인율. 조회에 실패하면 _discountRateLoaded = false
		private decimal productDiscountRate;
		private bool _discountRateLoaded;
		private DateTime transactionDate;
		private int clientCode;
		public static int returnClientCode = -1;
		private List<Document> _documentList = null;

		class Rate
		{
			public double DiscountRate { get; set; }
		}

		public TransactionWindow()
		{
			InitializeComponent();

			ChoiceTB.Focus();
		}

		private void ChoiceTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (ChoiceTB.Text == "")
				{
					Close();
				}
				else
				{
					ChoiceTB.Text = "";
				}
			}

			if (e.Key == Key.Enter)
			{
				if (!int.TryParse(ChoiceTB.Text, out choice) || choice < 1 || choice > 3)
					return;

				YearTB.Focus();
			}
		}

		private void ChoiceTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotUnderboundNumber(e.Text, 1, 3);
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

		private void YearTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (YearTB.Text == "")
				{
					ChoiceTB.Text = "";
					ChoiceTB.Focus();
				}
				else
				{
					YearTB.Text = "";
				}
			}

			if (e.Key == Key.Enter)
			{
				DateInput.FillYear(YearTB);
				MonthTB.Focus();
			}
		}

		private void MonthTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (MonthTB.Text == "")
				{
					YearTB.Text = "";
					YearTB.Focus();
				}
				else
				{
					MonthTB.Text = "";
				}
			}

			if (e.Key == Key.Enter)
			{
				DateInput.FillMonth(MonthTB);
				DayTB.Focus();
			}
		}

		private void DayTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (DayTB.Text == "")
				{
					MonthTB.Text = "";
					MonthTB.Focus();
				}
				else
				{
					DayTB.Text = "";
				}
			}

			if (e.Key == Key.Enter)
			{
				DateInput.FillDay(DayTB);

				if (!DateInput.TryMake(YearTB.Text, MonthTB.Text, DayTB.Text, out transactionDate))
				{
					MessageBox.Show("없는 날짜입니다. 날짜를 다시 입력하세요.", "날짜 오류", MessageBoxButton.OK, MessageBoxImage.Error);
					Bubble.bubble = true;
					MonthTB.Text = DayTB.Text = "";
					MonthTB.Focus();
					return;
				}

				// 입력한 날짜와 오늘 날짜가 다름
				if (transactionDate != DateTime.Today)
				{
					var check = MessageBox.Show(
						$"입력한 날짜({transactionDate:yy/MM/dd})가 오늘과 다릅니다.\n\n" +
						"지난 날짜의 전표를 보거나 고치려면 [확인]을,\n날짜를 다시 입력하려면 [취소]를 누르세요.",
						"날짜 확인",
						MessageBoxButton.OKCancel,
						MessageBoxImage.Warning);
					Bubble.bubble = true;
					if (check != MessageBoxResult.OK)
					{
						DayTB.Text = "";
						DayTB.Focus();
						return;
					}
				}

				ClientCodeTB.Focus();
			}
		}

		private void ClientCodeTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			if (e.Text == "P" || e.Text == "p")
				e.Handled = false;
			else
				e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void ClientCodeTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (ClientCodeTB.Text == "")
				{
					DayTB.Text = "";
					DayTB.Focus();
				}
				else
				{
					ClientNameTB.Text = "";
					ClientCodeTB.Text = "";
				}
			}

			if (e.Key == Key.F5)
			{
				new ClientHintWindow().ShowDialog();
				if (returnClientCode != -1)
				{
					ClientCodeTB.Text = returnClientCode.ToString();
					ClientCodeTB.Select(ClientCodeTB.Text.Length, 0);
					returnClientCode = -1;
				}
			}

			if (e.Key == Key.Enter)
			{
				e.Handled = true;

				// 공지사항 처리
				if (ClientCodeTB.Text == "P" || ClientCodeTB.Text == "p")
				{
					AlarmSession();
					return;
				}
				// 공지사항 끝

				if (!int.TryParse(ClientCodeTB.Text, out clientCode))
				{
					return;
				}

				if (choice == 2)
				{
					var check = MessageBox.Show("(덤)전표가 맞습니까?", "확인", MessageBoxButton.OKCancel, MessageBoxImage.Question);
					Bubble.bubble = true;
					if (check == MessageBoxResult.Cancel)
					{
						return;
					}
				}
				else if (choice == 3)
				{
					var check = MessageBox.Show("환입전표가 맞습니까?", "확인", MessageBoxButton.OKCancel, MessageBoxImage.Question);
					Bubble.bubble = true;
					if (check == MessageBoxResult.Cancel)
					{
						return;
					}
				}

				// false: 거래처코드가 거래처 DB에 등록되어있지 않음
				// true: 거래처코드가 거래처 DB에 등록되어있음
				if (!ShowNameByCode(ClientCodeTB.Text))
				{
					MessageBox.Show("거래처코드가 거래처 DB에 등록되어있지 않습니다.", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
					Bubble.bubble = true;
					return;
				}

				RenderTopMenu();

				if (IsOnDBByChoiceDateCode()) // 전표가 이미 남아있는 상황
				{
					// Datagrid를 표시해야함
					LoadGrid();
					DG.Visibility = Visibility.Visible;

					// 추가 선택을 고르게함
					AppendStackPanel.Visibility = Visibility.Visible;
					AppendTB.Focus();
				}
				else // 새로 전표 찍어야 되는 상황
				{
					appendChoice = 0;
					InputProductAndOptionGrid.Visibility = Visibility.Visible;
					ProductCodeTB.Focus();
				}
			}
		}

		private void AlarmSession()
		{
			AlarmSP.Visibility = Visibility.Visible;

			DB.Conn.CreateTable<Alarm>();

			Alarm alarmObj = DB.Conn.Table<Alarm>().ToList().FirstOrDefault();

			if (alarmObj != null)
			{
				AlarmTB1.Text = alarmObj.AlarmString1;
				AlarmTB2.Text = alarmObj.AlarmString2;
			}

			if (AlarmTB2.Text != "")
			{
				AlarmTB2.Select(AlarmTB2.Text.Length, 0);
				AlarmTB2.Focus();
			}
			else
			{
				AlarmTB1.Select(AlarmTB1.Text.Length, 0);
				AlarmTB1.Focus();
			}
		}

		private void AlarmTB1_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape && AlarmTB1.Text == "")
			{
				Bubble.bubble = true;
				AlarmSP.Visibility = Visibility.Hidden;
				AlarmTB1.Text = AlarmTB2.Text = "";
				ClientCodeTB.Text = "";
				ClientCodeTB.Focus();
			}
			else if (e.Key == Key.Escape && AlarmTB1.Text != "")
			{
				AlarmTB1.Text = "";
			}
			else if (e.Key == Key.Enter)
			{
				AlarmTB2.Focus();
			}
		}

		private void AlarmTB2_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape && AlarmTB2.Text == "")
			{
				AlarmTB1.Focus();
				AlarmTB1.Select(AlarmTB1.Text.Length, 0);
			}
			else if (e.Key == Key.Escape && AlarmTB2.Text != "")
			{
				AlarmTB2.Text = "";
			}
			else if (e.Key == Key.Enter)
			{
				Alarm alarmObj = DB.Conn.Table<Alarm>().ToList().FirstOrDefault();

				if (alarmObj == null)
				{
					alarmObj = new Alarm();
					alarmObj.AlarmString1 = AlarmTB1.Text;
					alarmObj.AlarmString2 = AlarmTB2.Text;

					DB.Conn.Insert(alarmObj);
				}
				else
				{
					alarmObj.AlarmString1 = AlarmTB1.Text;
					alarmObj.AlarmString2 = AlarmTB2.Text;
					DB.Conn.Update(alarmObj);
				}

				AlarmTB1.Text = AlarmTB2.Text = "";
				AlarmSP.Visibility = Visibility.Hidden;
				ClientCodeTB.Text = "";
				ClientCodeTB.Focus();
			}
		}

		/// <summary>
		/// 위쪽 월집계 표시. 모두 "처리일" 기준으로 계산한다.
		/// (예전에는 현재미수만 가장 최근 원장 기준이라 지난 날짜를 보면 숫자가 맞지 않았다)
		/// </summary>
		private void RenderTopMenu()
		{
			try
			{
				foundClient = DB.Conn.Find<Client>(clientCode) ?? foundClient;

				DateTime monthStart = new DateTime(transactionDate.Year, transactionDate.Month, 1);
				var monthRows = LedgerService.GetRows(clientCode)
					.Where(cl => cl.TransactionDate >= monthStart && cl.TransactionDate <= transactionDate)
					.ToList();

				MonthSellMoneyTB.Text = String.Format("{0:#,0}", monthRows.Sum(cl => cl.TodaySellMoney));
				MonthDepositMoneyTB.Text = String.Format("{0:#,0}", monthRows.Sum(cl => cl.TodayDepositMoney));
				MonthRefundMoneyTB.Text = String.Format("{0:#,0}", monthRows.Sum(cl => cl.TodayRefundMoney));
				PrevMonthLeftMoneyTB.Text = String.Format("{0:#,0}", LedgerService.GetBalanceBefore(clientCode, monthStart));
				CurrentLeftMoneyTB.Text = String.Format("{0:#,0}", LedgerService.GetBalanceAsOf(clientCode, transactionDate));

				LastTransactionDateTB.Text = foundClient == null || foundClient.FinalTransactionDate == DateTime.MinValue
					? ""
					: foundClient.FinalTransactionDate.ToString("yy/MM/dd");
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex.ToString());
				MessageBox.Show("월집계를 불러오는데 실패하였습니다.", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				Bubble.bubble = true; // Enter로 닫은 키가 다시 처리되어 오류창이 반복되던 문제
			}
		}

		private bool IsOnDBByChoiceDateCode()
		{
			return GetDocuments(onlyThisChoice: true).Count > 0;
		}

		/// <summary>이 거래처·처리일의 전표 줄 (onlyThisChoice면 현재 전표구분만)</summary>
		private List<Document> GetDocuments(bool onlyThisChoice)
		{
			return DB.Conn.Table<Document>()
				.Where(t => t.ClientCode == clientCode && t.TransactionDate == transactionDate)
				.ToList()
				.Where(t => !onlyThisChoice || t.Choice == choice)
				.OrderBy(t => t.AppendOption0)
				.ThenBy(t => t.AppendOption1)
				.ThenBy(t => t.AppendOption2)
				.ThenBy(t => t.ProductCode)
				.ToList();
		}

		/// <summary>현재 전표구분의 줄을 표에 표시하고 합계를 다시 계산</summary>
		private void LoadGrid()
		{
			try
			{
				_documentList = GetDocuments(onlyThisChoice: true);
				DG.ItemsSource = null;
				DG.ItemsSource = _documentList;

				TotalCountTB.Text = String.Format("{0:#,0}", _documentList.Sum(d => d.ProductCount));
				TotalDiscountPriceTB.Text = String.Format("{0:#,0}", _documentList.Sum(d => (long)d.DiscountPrice));
				TotalPriceTB.Text = String.Format("{0:#,0}", _documentList.Sum(d => (long)d.Price));
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex.ToString());
			}
		}

		private bool ShowNameByCode(string codeStr)
		{
			int parsedCode;
			if (int.TryParse(codeStr, out parsedCode))
			{
				try
				{
					foundClient = DB.Conn.Find<Client>(parsedCode);
					if (foundClient == null)
						return false;
					else
					{
						ClientNameTB.Text = foundClient.ClientName;
						return true;
					}
				}
				catch (Exception ex)
				{
					Debug.WriteLine(ex.ToString());
					MessageBox.Show("거래처 DB에서 오류가 발생했습니다.", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
					Bubble.bubble = true; // Enter로 닫은 키가 다시 처리되어 오류창이 반복되던 문제
					return false;
				}
			}
			else
			{
				return false;
			}
		}

		// block bubbling
		private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
		{
			if (Bubble.bubble)
			{
				e.Handled = true;
				Bubble.bubble = false;
				return;
			}
		}

		private void ResetClientArea()
		{
			PrevMonthLeftMoneyTB.Text = MonthSellMoneyTB.Text = MonthDepositMoneyTB.Text = MonthRefundMoneyTB.Text =
				CurrentLeftMoneyTB.Text = LastTransactionDateTB.Text =
				ClientCodeTB.Text = ClientNameTB.Text = "";
			TotalCountTB.Text = TotalDiscountPriceTB.Text = TotalPriceTB.Text = "0";
			DG.ItemsSource = null;
			DG.Visibility = Visibility.Hidden;
			ClientCodeTB.Focus();
		}

		private void AppendTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (AppendTB.Text == "")
				{
					AppendStackPanel.Visibility = Visibility.Hidden;
					ResetClientArea();
				}
				else
				{
					AppendTB.Text = "";
				}
			}

			if (e.Key == Key.Enter)
			{
				if (AppendTB.Text == "")
					appendChoice = 0;
				else
				{
					if (!int.TryParse(AppendTB.Text, out appendChoice))
						return;
				}

				AppendTB.Text = "";
				AppendStackPanel.Visibility = Visibility.Hidden;
				InputProductAndOptionGrid.Visibility = Visibility.Visible;
				ProductCodeTB.Focus();
			}
		}

		private void AppendTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			if (!(e.Text == "1" || e.Text == "2"))
				e.Handled = true;
			if (AppendTB.Text.Length != 0)
				e.Handled = true;
		}

		public static string returnProductCode = "";

		public class PrintMonth
		{
			public string PrevMonthLeftMoney { get; set; }
			public string ThisMonthSellingMoney { get; set; }
			public string ThisMonthRefundMoney { get; set; }
			public string ThisMonthDepositMoney { get; set; }
		}

		private void ProductCodeTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter && ProductCodeTB.Text == "")
				return;

			if (e.Key == Key.Escape)
			{
				if (ProductCodeTB.Text == "")
				{
					PrintOptionLB.Visibility = Visibility.Visible;
					InputProductAndOptionGrid.Visibility = Visibility.Hidden;
					ResetClientArea();
				}
				else
					ProductCodeTB.Text = "";
			}

			if (e.Key == Key.F5)
			{
				new ProductHintWindow().ShowDialog();
				if (returnProductCode != "")
				{
					ProductCodeTB.Text = returnProductCode;
					ProductCodeTB.Select(ProductCodeTB.Text.Length, 0);
					returnProductCode = "";
				}
			}

			if (e.Key == Key.Enter)
			{
				PrintOptionLB.Visibility = Visibility.Hidden;

				string command = ProductCodeTB.Text.ToUpperInvariant();

				if (command == "P" || command == "P0" || command == "P1" || command == "P2")
				{
					if (DG.Items.Count > 0)
					{
						PrintMonth printout = new PrintMonth();
						printout.PrevMonthLeftMoney = PrevMonthLeftMoneyTB.Text;
						printout.ThisMonthSellingMoney = MonthSellMoneyTB.Text;
						printout.ThisMonthRefundMoney = MonthRefundMoneyTB.Text;
						printout.ThisMonthDepositMoney = MonthDepositMoneyTB.Text;

						// 출고·환입을 한 장에 같이 찍으므로 전표구분과 관계없이 그날 전표 전체를 넘긴다
						new PrintTransactionWindow(command, transactionDate, foundClient, GetDocuments(onlyThisChoice: false), printout, this).Show();
					}
					return;
				}
				if (command == "I")
				{
					ProductCodeTB.Visibility = PrintOptionLB.Visibility = Visibility.Hidden;
					DepositLB.Visibility = DepositTB.Visibility = DepositGuideLB.Visibility = Visibility.Visible;
					DepositTB.Focus();
					ProductCodeTB.Text = "";
					return;
				}
				if (command == "DDD")
				{
					UpdateDBInDeletingEvent();
					return;
				}

				if (IsOnProductDBByCode(ProductCodeTB.Text))
				{
					ProductNameTB.Visibility = Visibility.Visible;

					// 수량
					ProductCountTB.Visibility = Visibility.Visible;
					ProductCountTB.Focus();
				}
				else // 제품을 전표에 입력했는데 제품이 없는 경우
				{
					var check = MessageBox.Show("제품이 데이터베이스에 없습니다. 등록하러 가시겠습니까?", "DB에 없음", MessageBoxButton.OKCancel, MessageBoxImage.Question);
					Bubble.bubble = true;
					if (check == MessageBoxResult.Cancel)
					{
						return;
					}

					new ProductWindow().Show();
					return;
				}
			}
		}

		/// <summary>DDD: 현재 전표구분의 이 날짜 전표를 모두 지우고 원장 금액도 되돌린다</summary>
		private void UpdateDBInDeletingEvent()
		{
			ProductCodeTB.Text = "";

			List<Document> prevData = GetDocuments(onlyThisChoice: true);
			if (prevData.Count == 0)
				return;

			var check = MessageBox.Show(
				$"{transactionDate:yy/MM/dd} {foundClient?.ClientName} 의 이 전표 {prevData.Count}줄을 모두 삭제합니다. 삭제할까요?",
				"전표 삭제",
				MessageBoxButton.YesNo,
				MessageBoxImage.Warning,
				MessageBoxResult.No);
			Bubble.bubble = true;
			if (check != MessageBoxResult.Yes)
				return;

			try
			{
				int sum = checked(prevData.Sum(d => d.DiscountPrice));

				DB.Conn.RunInTransaction(() =>
				{
					foreach (Document data in prevData)
						DB.Conn.Delete<Document>(data.ID);

					if (choice == 1)
						LedgerService.ApplyDelta(clientCode, transactionDate, -sum, 0, 0);
					else if (choice == 3)
						LedgerService.ApplyDelta(clientCode, transactionDate, 0, -sum, 0);
					// 덤(2)은 금액이 없음
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex.ToString());
				MessageBox.Show("DDD 삭제 중 오류가 발생하였습니다.", "DB 삭제 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				Bubble.bubble = true;
			}

			LoadGrid();
			RenderTopMenu();
		}

		private void DepositTB_GotFocus(object sender, RoutedEventArgs e)
		{
			ClientLedger row = LedgerService.GetRow(clientCode, transactionDate);
			DepositGuideLB.Content = String.Format("{0:#,0}", row?.TodayDepositMoney ?? 0);

			DepositTB.Focus();
		}

		private void DepositTB_KeyUp(object sender, KeyEventArgs e)
		{
			int depositMoney;

			if (e.Key == Key.Escape && DepositTB.Text == "")
			{
				ProductCodeTB.Visibility = PrintOptionLB.Visibility = Visibility.Visible;
				DepositLB.Visibility = DepositTB.Visibility = DepositGuideLB.Visibility = Visibility.Hidden;
				ProductCodeTB.Focus();
			}

			if (e.Key == Key.Escape && DepositTB.Text != "")
			{
				DepositTB.Text = "";
			}

			if (e.Key == Key.Enter && int.TryParse(DepositTB.Text, out depositMoney))
			{
				DepositDB(depositMoney);
				ProductCodeTB.Visibility = PrintOptionLB.Visibility = Visibility.Visible;
				DepositLB.Visibility = DepositTB.Visibility = DepositGuideLB.Visibility = Visibility.Hidden;
				DepositTB.Text = "";
				ProductCodeTB.Text = "";
				ProductCodeTB.Focus();
			}
		}

		/// <summary>
		/// 입금 처리. 예전에는 "가장 최근 원장"과 날짜가 다르면 무조건 새 행을 만들어
		/// 같은 날짜 원장이 두 개 생기고 미수금현황에서 두 번 더해졌다.
		/// </summary>
		private void DepositDB(int depositMoney)
		{
			if (depositMoney == 0)
				return;

			try
			{
				DB.Conn.RunInTransaction(() =>
				{
					LedgerService.ApplyDelta(clientCode, transactionDate, 0, 0, depositMoney);
					LedgerService.TouchClientDates(clientCode, transactionDate, transaction: true, deposit: true, refund: false);
				});

				RenderTopMenu();
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex.ToString());
				MessageBox.Show("입금을 처리하는데 실패하였습니다.", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				Bubble.bubble = true;
			}
		}

		private void DepositTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspaceMinus(e.Text);
		}

		private bool IsOnProductDBByCode(string productCode)
		{
			productObject = DB.Conn.Find<Product>(productCode);

			if (productObject != null)
			{
				ProductNameTB.Text = productObject.ProductName;
				return true;
			}
			else
				return false;
		}

		private void ProductCountTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (ProductCountTB.Text == "")
				{
					ProductCountTB.Visibility = Visibility.Hidden;
					ProductCodeTB.Text = "";
					ProductNameTB.Text = "";
					ProductCodeTB.Focus();
				}
				else
				{
					ProductCountTB.Text = "";
				}
			}

			if (e.Key == Key.Enter)
			{
				if (ProductCountTB.Text == "")
					ProductCountTB.Text = "1";

				// 0개, "-" 같은 잘못된 입력, 10만개 이상은 받지 않음
				// (예전에는 0개 줄이 저장되어 출력할 때 0으로 나누다 프로그램이 꺼졌다)
				if (!int.TryParse(ProductCountTB.Text, out productCount) || productCount == 0 || Math.Abs(productCount) > 99999)
				{
					MessageBox.Show("수량을 확인하세요. (0은 입력할 수 없고, 최대 99,999개)", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Error);
					Bubble.bubble = true;
					ProductCountTB.Text = "";
					return;
				}

				DiscountPercentStackPanel.Visibility = Visibility.Visible;
				DiscountPercentTB.Focus();
			}
		}

		private void DiscountPercentTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (DiscountPercentTB.Text == "")
				{
					ProductCountTB.Text = DiscountPercentTB.Text = "";
					DiscountPercentStackPanel.Visibility = Visibility.Hidden;
					ProductCountTB.Focus();
				}
				else
				{
					DiscountPercentTB.Text = "";
				}
			}

			if (e.Key == Key.Enter)
			{
				decimal rate;
				if (DiscountPercentTB.Text == "")
				{
					// 기본 할인율을 못 불러왔으면 이전 제품의 할인율이 쓰이지 않도록 직접 입력을 받는다
					if (!_discountRateLoaded)
					{
						MessageBox.Show("이 제품의 기본 할인율이 없습니다. 할인율을 직접 입력하세요.", "할인율 없음", MessageBoxButton.OK, MessageBoxImage.Warning);
						Bubble.bubble = true;
						return;
					}
					rate = productDiscountRate;
				}
				else if (!decimal.TryParse(DiscountPercentTB.Text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out rate) || rate > 999.99m)
				{
					MessageBox.Show("할인율을 확인하세요. (0 ~ 999.99)", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Error);
					Bubble.bubble = true;
					DiscountPercentTB.Text = "";
					return;
				}

				// Datagrid를 표시해야 함
				DG.Visibility = Visibility.Visible;
				UpdateDB(rate);

				DiscountPercentStackPanel.Visibility = Visibility.Hidden;
				ProductCountTB.Visibility = Visibility.Hidden;
				ProductNameTB.Visibility = Visibility.Hidden;
				PrintOptionLB.Visibility = Visibility.Visible;
				ProductCodeTB.Text = ProductNameTB.Text = ProductCountTB.Text = DiscountPercentTB.Text = "";
				ProductCodeTB.Focus();
			}
		}

		private void DiscountPercentTB_GotFocus(object sender, RoutedEventArgs e)
		{
			// 이전 제품의 할인율이 남지 않도록 먼저 지운다
			_discountRateLoaded = false;
			productDiscountRate = 0;
			BaseDiscountPercentLB.Content = "";

			try
			{
				var query = DB.Conn.Query<Rate>(@"
SELECT d.DiscountRate
FROM Client c, Discount d, Product p
WHERE c.PercentCode = d.DiscountCode
AND d.BrandCode = p.BrandCode
AND p.ProductCode = ?
AND c.ClientCode = ?;
", productObject.ProductCode, clientCode).FirstOrDefault();

				if (query != null)
				{
					productDiscountRate = (decimal)query.DiscountRate;
					_discountRateLoaded = true;
					BaseDiscountPercentLB.Content = productDiscountRate.ToString("F2");
					return;
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex.ToString());
			}

			MessageBox.Show("이 거래처·제품에 맞는 할인율이 등록되어 있지 않습니다. 할인율을 직접 입력하세요.", "할인율 없음", MessageBoxButton.OK, MessageBoxImage.Warning);
			Bubble.bubble = true;
		}

		private void ProductCountTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspaceMinus(e.Text);
		}

		private void DiscountPercentTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspaceDot(e.Text);
		}

		/// <summary>
		/// 전표 한 줄 입력.
		///   단가 = 정가 × 할인율 ÷ 100, 원 미만 절사
		///   금액 = 단가 × 수량
		/// → 한 번에 넣든 나눠 넣든 금액이 같고, 출력되는 단가 × 수량이 항상 금액과 맞는다.
		/// 같은 제품·같은 추가구분·같은 정가·같은 단가인 줄이 있으면 그 줄에 더하고,
		/// 할인율이나 정가가 달라 단가가 다르면 다른 줄로 기록한다.
		/// </summary>
		private void UpdateDB(decimal rate)
		{
			try
			{
				int unitDiscountPrice = DiscountAmount(productObject.Price, rate);
				int addPrice = checked(productObject.Price * productCount);
				int addDiscountPrice = checked(unitDiscountPrice * productCount);

				int option0 = appendChoice == 0 ? 1 : 0;
				int option1 = appendChoice == 1 ? 1 : 0;
				int option2 = appendChoice == 2 ? 1 : 0;

				DB.Conn.RunInTransaction(() =>
				{
					List<Document> sameProduct = GetDocuments(onlyThisChoice: true).Where(t =>
						t.ProductCode == productObject.ProductCode &&
						t.AppendOption0 == option0 &&
						t.AppendOption1 == option1 &&
						t.AppendOption2 == option2).ToList();

					Document existing = sameProduct.FirstOrDefault(t =>
						t.Price == (long)productObject.Price * t.ProductCount &&
						t.DiscountPrice == (long)unitDiscountPrice * t.ProductCount);

					// 취소(음수 수량)인데 그 사이 정가나 할인율이 바뀌어 같은 단가 줄이 없으면
					// 원래 입력한 줄을 찾아 그 줄의 단가로 뺀다.
					// 예전에는 새 단가로 따로 줄이 생겨 수량은 0인데 금액이 남았다 (10,000×10 입력 후 정가 11,000에서 -10 → 판매 -6,000)
					if (existing == null && productCount < 0)
					{
						Document original = sameProduct
							.Where(t => t.ProductCount > 0)
							.OrderByDescending(t => t.ProductCount >= -productCount)
							.ThenByDescending(t => t.ID)
							.FirstOrDefault();

						if (original != null)
						{
							existing = original;
							addPrice = checked(original.Price / original.ProductCount * productCount);
							addDiscountPrice = checked(original.DiscountPrice / original.ProductCount * productCount);
						}
					}

					if (existing == null)
					{
						DB.Conn.Insert(new Document
						{
							Choice = choice,
							TransactionDate = transactionDate,
							ClientCode = clientCode,
							ProductCode = productObject.ProductCode,
							ProductName = productObject.ProductName,
							ProductCount = productCount,
							Price = addPrice,
							DiscountPrice = addDiscountPrice,
							AppendOption0 = option0,
							AppendOption1 = option1,
							AppendOption2 = option2,
						});
					}
					else
					{
						// 이미 있는거에 추가된거를 업데이트
						existing.ProductCount = checked(existing.ProductCount + productCount);
						existing.Price = checked(existing.Price + addPrice);
						existing.DiscountPrice = checked(existing.DiscountPrice + addDiscountPrice);

						if (existing.ProductCount != 0)
							DB.Conn.Update(existing);
						else
							DB.Conn.Delete(existing);
					}

					// ClientLedger 테이블 수정
					if (choice == 1) // 출고
					{
						LedgerService.ApplyDelta(clientCode, transactionDate, addDiscountPrice, 0, 0);
						LedgerService.TouchClientDates(clientCode, transactionDate, transaction: true, deposit: false, refund: false);
					}
					else if (choice == 3) // 환입
					{
						LedgerService.ApplyDelta(clientCode, transactionDate, 0, addDiscountPrice, 0);
						LedgerService.TouchClientDates(clientCode, transactionDate, transaction: true, deposit: false, refund: true);
					}
					// 덤(2)은 금액 처리가 없음
				});

				LoadGrid();
				RenderTopMenu();
			}
		catch (OverflowException)
			{
				MessageBox.Show("금액이 너무 커서 처리할 수 없습니다. 수량을 확인하세요.", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				Bubble.bubble = true;
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex.ToString());
				MessageBox.Show("표에 데이터를 입력하는데 실패하였습니다.", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				Bubble.bubble = true;
			}
		}

		/// <summary>정가 × 할인율 ÷ 100, 원 미만 절사</summary>
		public static int DiscountAmount(int price, decimal rate)
		{
			return checked((int)Math.Truncate(price * rate / 100m));
		}

		private void ProductCountTB_GotFocus(object sender, RoutedEventArgs e)
		{
			ProductCountTB.Select(ProductCountTB.Text.Length, 0);
		}
	}
}
