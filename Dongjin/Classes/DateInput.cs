using System;
using System.Globalization;
using System.Windows.Controls;

namespace Dongjin.Classes
{
	/// <summary>
	/// 년/월/일 두 자리 입력칸 처리.
	/// 빈칸이면 오늘 값으로 채우고, 한 자리면 앞에 0을 붙인다. ("3" → "03")
	/// 예전에는 한 자리 입력도 오늘 값으로 바뀌어 엉뚱한 날짜에 전표가 들어갔다.
	/// </summary>
	static class DateInput
	{
		public static void FillYear(TextBox tb)
		{
			int thisYear = DateTime.Now.Year % 100;
			if (tb.Text.Length == 0)
				tb.Text = thisYear.ToString("00");
			else if (tb.Text.Length == 1)
				tb.Text = (thisYear / 10).ToString() + tb.Text; // "6" → "26"
		}

		public static void FillMonth(TextBox tb)
		{
			Fill(tb, DateTime.Now.Month);
		}

		public static void FillDay(TextBox tb)
		{
			Fill(tb, DateTime.Now.Day);
		}

		private static void Fill(TextBox tb, int todayValue)
		{
			if (tb.Text.Length == 0)
				tb.Text = todayValue.ToString("00");
			else if (tb.Text.Length == 1)
				tb.Text = "0" + tb.Text;
		}

		/// <summary>두 자리 년/월/일 문자열로 날짜를 만든다. 없는 날짜(13월, 2월 30일 등)면 false.</summary>
		public static bool TryMake(string yy, string mm, string dd, out DateTime date)
		{
			date = DateTime.MinValue;

			if (!int.TryParse(yy, out int y) || !int.TryParse(mm, out int m) || !int.TryParse(dd, out int d))
				return false;
			if (y < 0 || y > 99 || m < 1 || m > 12 || d < 1)
				return false;
			if (d > DateTime.DaysInMonth(2000 + y, m))
				return false;

			date = new DateTime(2000 + y, m, d);
			return true;
		}

		/// <summary>"-1,234" 같은 금액 문자열을 정수로</summary>
		public static bool TryParseMoney(string text, out int money)
		{
			return int.TryParse(text.Replace(",", "").Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out money);
		}
	}
}
