using Dongjin.Classes;
using Dongjin.Table;
using SQLite;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Dongjin.Windows.MenuWindow.BaseWork
{
	/// <summary>
	/// ClientsWindow.xaml에 대한 상호 작용 논리
	/// </summary>
	public partial class ClientsWindow : Window
	{
		private SQLiteConnection conn;
		private SynchronizationContext syscContext;
		List<TextBox> textBoxes = new List<TextBox>();
		private bool isOnDBByCode = true;
		private bool UpdateCommanding = false;
		private int _clientCode;
		private DateTime _nowDate;

		// 화면에 불러왔을 때의 값. 저장할 때 바뀐 것만 원장에 반영하려고 기억해 둔다.
		// (예전에는 조회만 하고 Enter를 눌러도 원장 금액을 덮어썼다)
		private int _origLeftMoney;
		private int _origTodaySell;
		private int _origTodayDeposit;
		private int _origTodayRefund;
		private DateTime _origFinalTransactionDate = DateTime.MinValue;
		private DateTime _origFinalDepositDate = DateTime.MinValue;
		private DateTime _origFinalRefundDate = DateTime.MinValue;

		public ClientsWindow()
		{
			InitializeComponent();

			conn = DB.Conn;
			syscContext = SynchronizationContext.Current;

			SetDate();

			// 거래처코드에 포커싱
			tb4.Focus();
			SetList();
		}

		private void SetDate()
		{
			tb1.Text = DateTime.Now.Year.ToString().Substring(2, 2);
			tb2.Text = DateTime.Now.Month.ToString("00");
			tb3.Text = DateTime.Now.Day.ToString("00");

			_nowDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
		}

		public void SetList()
		{
			textBoxes.Add(tbDetail1);
			textBoxes.Add(tbDetail2);
			textBoxes.Add(tbDetail3);
			textBoxes.Add(tbDetail4);
			textBoxes.Add(tbDetail51);
			textBoxes.Add(tbDetail52);
			textBoxes.Add(tbDetail53);
			textBoxes.Add(tbDetail61);
			textBoxes.Add(tbDetail62);
			textBoxes.Add(tbDetail63);
			textBoxes.Add(tbDetail71);
			textBoxes.Add(tbDetail72);
			textBoxes.Add(tbDetail73);
			textBoxes.Add(tbDetail8);
			textBoxes.Add(tbDetail9);
			textBoxes.Add(tbDetail10);
			textBoxes.Add(tbDetail11);
			textBoxes.Add(tbDetail12);
			textBoxes.Add(tbDetail13);
			textBoxes.Add(tbDetail14);
		}

		private void tb4_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void TB4_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (tb4.Text == "")
					Close();
				else
					tb4.Text = "";
			}

			if (e.Key == Key.Enter && int.TryParse(tb4.Text, out int code) && code > 0)
			{
				_clientCode = code;
				NextSession();
			}
		}

		public void NextSession()
		{
			// 이전 거래처 값이 남아 다른 거래처 원장에 저장되지 않도록 먼저 비운다
			_origLeftMoney = _origTodaySell = _origTodayDeposit = _origTodayRefund = 0;
			_origFinalTransactionDate = _origFinalDepositDate = _origFinalRefundDate = DateTime.MinValue;

			// 창을 연 채 자정이 지나도 당일분이 오늘 날짜로 들어가게 조회할 때마다 날짜를 새로 잡는다
			SetDate();

			Client client = conn.Find<Client>(_clientCode);

			if (client == null)
			{
				// 앞에서 조회한 다른 거래처의 상호·미수 등이 남아 새 거래처로 저장되지 않게 비운다
				foreach (TextBox tb in textBoxes)
					tb.Text = "";
				UpdateCommanding = false;
				isOnDBByCode = false;
				tbDetail1.Focus();
				return;
			}

			UpdateCommanding = false;

			isOnDBByCode = true;

			tbDetail1.Text = client.ClientName;
			tbDetail2.Text = client.Phone;
			tbDetail4.Text = client.PercentCode.ToString();

			_origFinalTransactionDate = client.FinalTransactionDate;
			_origFinalDepositDate = client.FinalDepositDate;
			_origFinalRefundDate = client.FinalRefundDate;
			ShowDate(client.FinalTransactionDate, tbDetail51, tbDetail52, tbDetail53);
			ShowDate(client.FinalDepositDate, tbDetail61, tbDetail62, tbDetail63);
			ShowDate(client.FinalRefundDate, tbDetail71, tbDetail72, tbDetail73);

			try
			{
				_origLeftMoney = LedgerService.GetLatestBalance(_clientCode);
				tbDetail3.Text = String.Format("{0:#,0}", _origLeftMoney);

				ClientLedger today = LedgerService.GetRow(_clientCode, _nowDate);
				_origTodaySell = today?.TodaySellMoney ?? 0;
				_origTodayDeposit = today?.TodayDepositMoney ?? 0;
				_origTodayRefund = today?.TodayRefundMoney ?? 0;

				tbDetail8.Text = String.Format("{0:#,0}", _origTodaySell);
				tbDetail9.Text = String.Format("{0:#,0}", _origTodayDeposit);
				tbDetail10.Text = String.Format("{0:#,0}", _origTodayRefund);

				// 당월: 연도까지 같아야 함 (예전에는 월만 비교해서 작년 같은 달이 더해졌다)
				DateTime monthStart = new DateTime(_nowDate.Year, _nowDate.Month, 1);
				var monthRows = LedgerService.GetRows(_clientCode)
					.Where(cl => cl.TransactionDate >= monthStart && cl.TransactionDate < monthStart.AddMonths(1))
					.ToList();

				tbDetail11.Text = String.Format("{0:#,0}", monthRows.Sum(cl => cl.TodaySellMoney));
				tbDetail12.Text = String.Format("{0:#,0}", monthRows.Sum(cl => cl.TodayDepositMoney));
				tbDetail13.Text = String.Format("{0:#,0}", monthRows.Sum(cl => cl.TodayRefundMoney));

				// 전월말 미수
				tbDetail14.Text = String.Format("{0:#,0}", LedgerService.GetBalanceBefore(_clientCode, monthStart));
			}
			catch (Exception ex)
			{
				Debug.WriteLine(ex.ToString());
				MessageBox.Show("거래처 원장을 불러오는데 실패하였습니다.", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
			}

			tbcmd.Focus();
		}

		private static void ShowDate(DateTime date, TextBox yy, TextBox mm, TextBox dd)
		{
			yy.Text = (date.Year % 100).ToString("00");
			mm.Text = date.Month.ToString("00");
			dd.Text = date.Day.ToString("00");
		}

		/// <summary>
		/// 두 자리 연도 입력칸을 날짜로. 예전에는 "23"을 그대로 써서 0023년이 저장되었다.
		/// 불러온 값을 그대로 두었으면 원래 날짜(기록 없음 = 01/01/01 포함)를 유지한다.
		/// </summary>
		private static bool TryReadDate(TextBox yy, TextBox mm, TextBox dd, DateTime original, out DateTime date)
		{
			if (yy.Text == (original.Year % 100).ToString("00") &&
				mm.Text == original.Month.ToString("00") &&
				dd.Text == original.Day.ToString("00"))
			{
				date = original;
				return true;
			}

			// 한 자리 입력 보정: 연도 "6" → "26" (예전에는 2006년이 되었다), 월·일 "3" → "03"
			if (yy.Text.Length == 1)
				DateInput.FillYear(yy);
			if (mm.Text.Length == 1)
				DateInput.FillMonth(mm);
			if (dd.Text.Length == 1)
				DateInput.FillDay(dd);

			return DateInput.TryMake(yy.Text, mm.Text, dd.Text, out date);
		}

		private void tbDetail1_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				if (UpdateCommanding)
				{
					tbcmd.Text = "";
					tbcmd.Focus();
				}
				else
				{
					tbDetail2.Focus();
				}
			}

			if (e.Key == Key.Escape)
			{
				if (tbDetail1.Text != "")
					tbDetail1.Text = "";
				else
				{
					if (UpdateCommanding)
						tbcmd.Focus();
					else
						tb4.Focus();
				}
			}
		}

		private void tbDetail2_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				if (UpdateCommanding)
				{
					tbcmd.Text = "";
					tbcmd.Focus();
				}
				else
				{
					tbDetail3.Focus();
				}
			}

			if (e.Key == Key.Escape)
			{
				if (tbDetail2.Text != "")
					tbDetail2.Text = "";
				else
				{
					if (UpdateCommanding)
						tbcmd.Focus();
					else
						tbDetail1.Focus();
				}
			}
		}

		private void tbDetail3_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				if (UpdateCommanding)
				{
					tbcmd.Text = "";
					tbcmd.Focus();
				}
				else
				{
					tbDetail4.Focus();
				}
			}

			if (e.Key == Key.Escape)
			{
				if (tbDetail3.Text != "")
					tbDetail3.Text = "";
				else
				{
					if (UpdateCommanding)
						tbcmd.Focus();
					else
						tbDetail2.Focus();
				}
			}
		}

		private void tbDetail4_KeyDown(object sender, KeyEventArgs e)
		{
			// 예전에는 Enter가 아니면 먼저 return 해서 ESC가 동작하지 않았다
			if (e.Key == Key.Escape)
			{
				if (tbDetail4.Text != "")
					tbDetail4.Text = "";
				else
				{
					if (UpdateCommanding)
						tbcmd.Focus();
					else
						tbDetail3.Focus();
				}
				return;
			}

			if (e.Key != Key.Enter)
				return;

			int percentCode;
			if (!int.TryParse(tbDetail4.Text, out percentCode))
			{
				MessageBox.Show("단가(%)구분 (또는 할인율코드)은 꼭 입력하셔야 합니다.", "논리 오류", MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			DB.Conn.CreateTable<Discount>();
			if (DB.Conn.Table<Discount>().Where(d => d.DiscountCode == percentCode).Count() == 0)
			{
				MessageBox.Show("할인율 테이블에 등록되어 있지 않은 코드입니다.", "할인율 에러", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			if (UpdateCommanding)
			{
				tbcmd.Text = "";
				tbcmd.Focus();
			}
			else
			{
				InitializeDetails();
				tbcmd.Focus();
			}
		}

		private void InitializeDetails()
		{
			if (isOnDBByCode == false)
			{
				tbDetail51.Text = "01";
				tbDetail52.Text = "01";
				tbDetail53.Text = "01";
				tbDetail61.Text = "01";
				tbDetail62.Text = "01";
				tbDetail63.Text = "01";
				tbDetail71.Text = "01";
				tbDetail72.Text = "01";
				tbDetail73.Text = "01";
				tbDetail8.Text = "0";
				tbDetail9.Text = "0";
				tbDetail10.Text = "0";
				tbDetail11.Text = "0";
				tbDetail12.Text = "0";
				tbDetail13.Text = "0";
				tbDetail14.Text = "0";
			}

			if (tbDetail3.Text == "")
				tbDetail3.Text = "0";
			if (tbDetail4.Text == "")
				tbDetail4.Text = "0";

		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			if (e.Key == Key.Tab)
			{
				e.Handled = true;
			}
			else
			{
				base.OnKeyDown(e);
			}
		}

		private void TBcmd_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				int updateNumber;
				int.TryParse(tbcmd.Text, out updateNumber);

				if (updateNumber >= 1 && updateNumber <= 10)
				{
					UpdateCommanding = true;
					tbcmd.Text = "";
					switch (updateNumber)
					{
						case 1:
							tbDetail1.Focus();
							tbDetail1.Select(tbDetail1.Text.Length, 0);
							break;
						case 2:
							tbDetail2.Focus();
							tbDetail2.Select(tbDetail2.Text.Length, 0);
							break;
						case 3:
							tbDetail3.Focus();
							tbDetail3.Select(tbDetail3.Text.Length, 0);
							break;
						case 4:
							tbDetail4.Focus();
							tbDetail4.Select(tbDetail4.Text.Length, 0);
							break;
						case 5:
							tbDetail51.Focus();
							tbDetail51.Select(tbDetail51.Text.Length, 0);
							break;
						case 6:
							tbDetail61.Focus();
							tbDetail61.Select(tbDetail61.Text.Length, 0);
							break;
						case 7:
							tbDetail71.Focus();
							tbDetail71.Select(tbDetail71.Text.Length, 0);
							break;
						case 8:
							tbDetail8.Focus();
							tbDetail8.Select(tbDetail8.Text.Length, 0);
							break;
						case 9:
							tbDetail9.Focus();
							tbDetail9.Select(tbDetail9.Text.Length, 0);
							break;
						case 10:
							tbDetail10.Focus();
							tbDetail10.Select(tbDetail10.Text.Length, 0);
							break;
					}
				}
				else if (tbcmd.Text == "D" || tbcmd.Text == "d")
				{
					tbcmd.Text = "";
					if (!isOnDBByCode)
						return;

					DeleteClient();
				}
				else
				{
					SaveClient();
				}
			}
			else if (e.Key == Key.Escape)
			{
				// 예전에는 수정 중 상태(UpdateCommanding)가 남아 다음 신규 등록이 막혔다
				ClearForm();
			}
		}

		private void DeleteClient()
		{
			var check = MessageBox.Show(
				$"거래처 {_clientCode} ({tbDetail1.Text}) 와 이 거래처의 원장·전표 기록이 모두 삭제됩니다.\n되돌릴 수 없습니다. 삭제할까요?",
				"거래처 삭제",
				MessageBoxButton.YesNo,
				MessageBoxImage.Warning,
				MessageBoxResult.No);
			if (check != MessageBoxResult.Yes)
				return;

			try
			{
				conn.RunInTransaction(() =>
				{
					conn.Execute("DELETE FROM Client WHERE ClientCode = ?;", _clientCode);
					conn.Execute("DELETE FROM ClientLedger WHERE ClientCode = ?;", _clientCode);
					conn.Execute("DELETE FROM Document WHERE ClientCode = ?;", _clientCode);
				});

				ClearForm();
			}
			catch (Exception ex)
			{
				MessageBox.Show("데이터베이스 삭제에 오류가 발생하였습니다", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				Debug.WriteLine(ex.ToString());
			}
		}

		private void SaveClient()
		{
			// 입력값 확인
			if (!DateInput.TryParseMoney(tbDetail3.Text, out int leftMoney) ||
				!DateInput.TryParseMoney(tbDetail8.Text, out int todaySell) ||
				!DateInput.TryParseMoney(tbDetail9.Text, out int todayDeposit) ||
				!DateInput.TryParseMoney(tbDetail10.Text, out int todayRefund))
			{
				MessageBox.Show("금액 칸을 확인하세요.", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			if (!TryReadDate(tbDetail51, tbDetail52, tbDetail53, _origFinalTransactionDate, out DateTime finalTransaction) ||
				!TryReadDate(tbDetail61, tbDetail62, tbDetail63, _origFinalDepositDate, out DateTime finalDeposit) ||
				!TryReadDate(tbDetail71, tbDetail72, tbDetail73, _origFinalRefundDate, out DateTime finalRefund))
			{
				MessageBox.Show("최종거래일·입금일·환입일 날짜를 확인하세요.", "날짜 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			Client client = new Client();
			client.ClientCode = _clientCode;
			client.ClientName = tbDetail1.Text;
			client.Phone = tbDetail2.Text;
			if (int.TryParse(tbDetail4.Text, out int percentCode))
				client.PercentCode = percentCode;
			client.FinalTransactionDate = finalTransaction;
			client.FinalDepositDate = finalDeposit;
			client.FinalRefundDate = finalRefund;

			try
			{
				conn.RunInTransaction(() =>
				{
					if (conn.Find<Client>(client.ClientCode) == null)
						conn.Insert(client);
					else
						conn.Update(client);

					// 당일 판매·입금·환입을 고쳤으면 오늘 원장 행에 차이만큼 반영 (미수도 같이 바뀜)
					LedgerService.ApplyDelta(_clientCode, _nowDate,
						todaySell - _origTodaySell,
						todayRefund - _origTodayRefund,
						todayDeposit - _origTodayDeposit);

					// 현재 미수를 직접 고쳤으면 가장 최근 원장의 미수를 그 값으로
					// (신규 거래처면 오늘 날짜로 기초 미수 행을 만든다)
					if (leftMoney != _origLeftMoney)
						LedgerService.SetLatestBalance(_clientCode, leftMoney, _nowDate);
				});

				ClearForm();
			}
			catch (Exception ex)
			{
				MessageBox.Show("데이터베이스 저장에 오류가 발생하였습니다", "DB 오류", MessageBoxButton.OK, MessageBoxImage.Error);
				Debug.WriteLine(ex.ToString());
			}
		}

		private void ClearForm()
		{
			UpdateCommanding = false;
			isOnDBByCode = false;
			foreach (TextBox tb in textBoxes)
				tb.Text = "";
			tbcmd.Text = "";
			tb4.Text = "";
			tb4.Focus();
		}

		private void tbDetail51_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbDetail52.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail51.Text != "")
					tbDetail51.Text = "";
				else
					tbcmd.Focus();
			}
		}

		private void tbDetail52_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbDetail53.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail52.Text != "")
					tbDetail52.Text = "";
				else
					tbDetail51.Focus();
			}
		}

		private void tbDetail53_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbcmd.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail53.Text != "")
					tbDetail53.Text = "";
				else
					tbDetail52.Focus();
			}
		}

		private void tbDetail61_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbDetail62.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail61.Text != "")
					tbDetail61.Text = "";
				else
					tbcmd.Focus();
			}
		}

		private void tbDetail62_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbDetail63.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail62.Text != "")
					tbDetail62.Text = "";
				else
					tbDetail61.Focus();
			}
		}

		private void tbDetail63_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbcmd.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail63.Text != "")
					tbDetail63.Text = "";
				else
					tbDetail62.Focus();
			}
		}

		private void tbDetail71_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbDetail72.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail71.Text != "")
					tbDetail71.Text = "";
				else
					tbcmd.Focus();
			}
		}

		private void tbDetail72_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbDetail73.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail72.Text != "")
					tbDetail72.Text = "";
				else
					tbDetail71.Focus();
			}
		}

		private void tbDetail73_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbcmd.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail73.Text != "")
					tbDetail73.Text = "";
				else
					tbDetail72.Focus();
			}
		}

		private void tbDetail8_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				tbcmd.Focus();
			}

			if (e.Key == Key.Escape)
			{
				if (tbDetail8.Text != "")
					tbDetail8.Text = "";
				else
					tbcmd.Focus();
			}
		}

		private void tbDetail9_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbcmd.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail9.Text != "")
					tbDetail9.Text = "";
				else
					tbcmd.Focus();
			}
		}

		private void tbDetail10_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
				tbcmd.Focus();

			if (e.Key == Key.Escape)
			{
				if (tbDetail10.Text != "")
					tbDetail10.Text = "";
				else
					tbcmd.Focus();
			}
		}

		private void tbDetail3_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspaceCommaMinus(e.Text);
		}

		private void tbDetail4_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail51_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail52_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail53_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail61_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail62_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail63_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail71_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail72_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail73_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspace(e.Text);
		}

		private void tbDetail8_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspaceComma(e.Text);
		}

		private void tbDetail9_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspaceComma(e.Text);
		}

		private void tbDetail10_PreviewTextInput(object sender, TextCompositionEventArgs e)
		{
			e.Handled = RegexClass.NotNumericBackspaceComma(e.Text);
		}
	}
}
