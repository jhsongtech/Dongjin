using Dongjin.Table;
using SQLite;
using System;

namespace Dongjin.Classes
{
	class DB
	{
		public static SQLiteConnection Conn { get; set; }

		/// <summary>로그인 직후 한 번 실행: 테이블 생성(새 열 추가 포함)과 예전 버전이 남긴 잘못된 데이터 정리</summary>
		public static void Initialize()
		{
			Conn.CreateTable<Alarm>();
			Conn.CreateTable<Brand>();
			Conn.CreateTable<Client>();
			Conn.CreateTable<ClientLedger>();
			Conn.CreateTable<Discount>();
			Conn.CreateTable<Document>();
			Conn.CreateTable<Product>();

			RepairClientDates();
		}

		/// <summary>
		/// 예전 거래처등록 화면은 두 자리 연도("23")를 그대로 연도로 저장해서
		/// 최종거래일 등이 0023년이 되었다. 2023년으로 되돌린다.
		/// (DateTime.MinValue = 0001-01-01 은 "기록 없음" 표시라 그대로 둔다)
		/// </summary>
		private static void RepairClientDates()
		{
			Conn.RunInTransaction(() =>
			{
				foreach (Client client in Conn.Table<Client>().ToList())
				{
					bool changed = false;
					client.FinalTransactionDate = FixYear(client.FinalTransactionDate, ref changed);
					client.FinalDepositDate = FixYear(client.FinalDepositDate, ref changed);
					client.FinalRefundDate = FixYear(client.FinalRefundDate, ref changed);
					if (changed)
						Conn.Update(client);
				}
			});
		}

		private static DateTime FixYear(DateTime date, ref bool changed)
		{
			if (date == DateTime.MinValue || date.Year >= 100)
				return date;

			changed = true;
			return date.AddYears(2000);
		}
	}
}
