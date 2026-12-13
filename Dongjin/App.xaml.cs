using System.Windows;

namespace Dongjin
{
	/// <summary>
	/// Interaction logic for App.xaml
	/// </summary>
	public partial class App : Application
	{
		static string databaseName = "Dongjin.db";
		public static string folderPath = @"C:\동진화장품";
		public static string databasePath = System.IO.Path.Combine(folderPath, databaseName);

		protected override void OnStartup(StartupEventArgs e)
		{
			base.OnStartup(e);

			// 하루 한 번 DB 백업 (로그인 화면이 뜨기 전, DB를 열기 전에 복사)
			Classes.DailyBackup.RunAtStartup();
		}
	}
}