using Dongjin.Table;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Dongjin.Classes
{
	/// <summary>
	/// 거래처 원장(ClientLedger) 계산을 한 곳에서 처리한다.
	/// 원장의 각 행은 "그날까지의 누적 미수(CurrentLeftMoney)"를 저장하므로
	/// 어떤 날짜의 판매·환입·입금이 바뀌면 그 뒤 날짜 행들의 미수도 같은 만큼 옮겨야 한다.
	/// </summary>
	static class LedgerService
	{
		/// <summary>거래처의 원장 행 전체 (날짜, 입력 순서대로)</summary>
		public static List<ClientLedger> GetRows(int clientCode)
		{
			return DB.Conn.Table<ClientLedger>()
				.Where(cl => cl.ClientCode == clientCode)
				.ToList()
				.OrderBy(cl => cl.TransactionDate)
				.ThenBy(cl => cl.ID)
				.ToList();
		}

		/// <summary>해당 날짜의 원장 행. 예전 버전에서 같은 날짜 행이 중복으로 생겼다면 마지막 행을 쓴다.</summary>
		public static ClientLedger GetRow(int clientCode, DateTime date)
		{
			return GetRows(clientCode).LastOrDefault(cl => cl.TransactionDate == date.Date);
		}

		public static ClientLedger GetLatestRow(int clientCode)
		{
			return GetRows(clientCode).LastOrDefault();
		}

		/// <summary>가장 최근 원장 기준 현재 미수</summary>
		public static int GetLatestBalance(int clientCode)
		{
			return GetLatestRow(clientCode)?.CurrentLeftMoney ?? 0;
		}

		/// <summary>date 날짜가 끝난 시점의 미수</summary>
		public static int GetBalanceAsOf(int clientCode, DateTime date)
		{
			return GetRows(clientCode).LastOrDefault(cl => cl.TransactionDate <= date.Date)?.CurrentLeftMoney ?? 0;
		}

		/// <summary>date 날짜가 시작되기 전(전날까지)의 미수</summary>
		public static int GetBalanceBefore(int clientCode, DateTime date)
		{
			return GetRows(clientCode).LastOrDefault(cl => cl.TransactionDate < date.Date)?.CurrentLeftMoney ?? 0;
		}

		/// <summary>
		/// date 날짜에 판매·환입·입금 변경분을 더한다. (음수면 빼기)
		/// 미수 = 전일미수 + 판매 - 환입 - 입금 이므로 이후 날짜 행들의 미수도 같이 옮긴다.
		/// </summary>
		public static void ApplyDelta(int clientCode, DateTime date, int sell, int refund, int deposit)
		{
			if (sell == 0 && refund == 0 && deposit == 0)
				return;

			date = date.Date;
			int balanceDelta = checked(sell - refund - deposit);

			ClientLedger row = GetRow(clientCode, date);
			if (row == null)
			{
				row = new ClientLedger
				{
					ClientCode = clientCode,
					TransactionDate = date,
					TodaySellMoney = sell,
					TodayRefundMoney = refund,
					TodayDepositMoney = deposit,
					CurrentLeftMoney = checked(GetBalanceBefore(clientCode, date) + balanceDelta),
				};
				DB.Conn.Insert(row);
			}
			else
			{
				row.TodaySellMoney = checked(row.TodaySellMoney + sell);
				row.TodayRefundMoney = checked(row.TodayRefundMoney + refund);
				row.TodayDepositMoney = checked(row.TodayDepositMoney + deposit);
				row.CurrentLeftMoney = checked(row.CurrentLeftMoney + balanceDelta);
				DB.Conn.Update(row);
			}

			ShiftLaterRows(clientCode, date, balanceDelta);
		}

		/// <summary>
		/// 거래처등록 화면에서 현재 미수를 직접 고쳤을 때: 고친 차이만큼을 today 날짜 행에 반영하고
		/// 그 뒤 날짜 행들도 같이 옮긴다. (today 행이 없으면 새로 만든다)
		/// 예전에는 가장 최근 원장 행(지난 날짜일 수도 있음)의 미수만 덮어써서
		/// 그날 판매·환입·입금과 미수가 맞지 않게 되고, 그날 명세서의 전일미수가 틀어졌다.
		/// </summary>
		public static void SetLatestBalance(int clientCode, int newBalance, DateTime today)
		{
			today = today.Date;
			int delta = checked(newBalance - GetLatestBalance(clientCode));
			if (delta == 0)
				return;

			ClientLedger row = GetRow(clientCode, today);
			if (row == null)
			{
				DB.Conn.Insert(new ClientLedger
				{
					ClientCode = clientCode,
					TransactionDate = today,
					CurrentLeftMoney = checked(GetBalanceBefore(clientCode, today) + delta),
				});
			}
			else
			{
				row.CurrentLeftMoney = checked(row.CurrentLeftMoney + delta);
				DB.Conn.Update(row);
			}

			ShiftLaterRows(clientCode, today, delta);
		}

		/// <summary>최종거래일·최종입금일·최종환입일을 갱신한다. 지난 날짜를 입력해도 날짜가 뒤로 가지 않게 한다.</summary>
		public static void TouchClientDates(int clientCode, DateTime date, bool transaction, bool deposit, bool refund)
		{
			Client client = DB.Conn.Find<Client>(clientCode);
			if (client == null)
				return;

			date = date.Date;
			if (transaction && client.FinalTransactionDate < date)
				client.FinalTransactionDate = date;
			if (deposit && client.FinalDepositDate < date)
				client.FinalDepositDate = date;
			if (refund && client.FinalRefundDate < date)
				client.FinalRefundDate = date;

			DB.Conn.Update(client);
		}

		private static void ShiftLaterRows(int clientCode, DateTime date, int delta)
		{
			if (delta == 0)
				return;

			foreach (ClientLedger later in GetRows(clientCode).Where(cl => cl.TransactionDate > date))
			{
				later.CurrentLeftMoney = checked(later.CurrentLeftMoney + delta);
				DB.Conn.Update(later);
			}
		}
	}
}
