using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Dongjin.Classes
{
	/// <summary>
	/// 하루 한 번, 프로그램을 처음 켤 때(로그인 전, DB를 열기 전) DB 파일을 통째로 복사해 둔다.
	///   C:\동진화장품\이전DB\Dongjin(2026-12-14).db
	///   문서\이전DB\Dongjin(2026-12-14).db
	/// 같은 날짜 파일이 이미 있으면 건너뛴다. 오래된 백업은 지우지 않는다.
	/// 복사본은 원본과 같은 비밀번호로 잠겨 있다. (나중에 비밀번호를 바꾸면 그 전 백업은 예전 비밀번호로 열림)
	/// 되살리려면 프로그램을 닫고 백업 파일을 C:\동진화장품\Dongjin.db 자리에 복사해 넣는다.
	/// </summary>
	static class DailyBackup
	{
		public const string FolderName = "이전DB";

		public static List<string> GetBackupFolders()
		{
			var folders = new List<string> { Path.Combine(App.folderPath, FolderName) };

			string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
			if (!string.IsNullOrEmpty(documents))
				folders.Add(Path.Combine(documents, FolderName));

			return folders;
		}

		public static string GetBackupFileName(DateTime date)
		{
			return $"Dongjin({date:yyyy-MM-dd}).db";
		}

		/// <summary>백업을 만든다. 실패한 폴더 목록을 돌려준다.</summary>
		public static List<string> Run(DateTime today)
		{
			var failed = new List<string>();

			// 처음 설치해서 아직 DB가 없으면 백업할 것도 없다
			if (!File.Exists(App.databasePath))
				return failed;

			string fileName = GetBackupFileName(today);
			foreach (string folder in GetBackupFolders())
			{
				try
				{
					string target = Path.Combine(folder, fileName);
					if (File.Exists(target))
						continue;

					Directory.CreateDirectory(folder);

					// 복사 도중 끊겨도 반쪽짜리 파일이 백업으로 남지 않게 임시 이름으로 복사한 뒤 바꾼다
					string temp = target + ".tmp";
					File.Copy(App.databasePath, temp, overwrite: true);
					File.Move(temp, target);
				}
				catch (Exception ex)
				{
					Debug.WriteLine(ex.ToString());
					failed.Add(folder);
				}
			}

			return failed;
		}

		/// <summary>프로그램 시작 때 호출. 실패해도 프로그램은 계속 쓸 수 있게 알리기만 한다.</summary>
		public static void RunAtStartup()
		{
			List<string> failed = Run(DateTime.Today);
			if (failed.Count > 0)
			{
				MessageBox.Show(
					"오늘 DB 백업을 만들지 못했습니다.\n\n" + string.Join("\n", failed) +
					"\n\n프로그램은 그대로 쓸 수 있습니다. 폴더 권한이나 디스크 공간을 확인하세요.",
					"백업 실패", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}
	}
}
