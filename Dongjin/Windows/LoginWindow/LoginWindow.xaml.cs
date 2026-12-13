using Dongjin.Classes;
using Dongjin.Table;
using SQLite;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Dongjin.Windows.LoginWindow
{
	/// <summary>
	/// LoginWindow.xaml에 대한 상호 작용 논리
	/// </summary>
	public partial class LoginWindow : Window
	{
		private List<Control> controls = new List<Control>();
		private int index = 0;

		public LoginWindow()
		{
			InitializeComponent();

			controls.Add(passwordBox1);
			controls.Add(label1);
			controls.Add(label2);
			controls.Add(label3);
			controls.Add(label4);
		}

		private void RenderUpdate()
		{
			// 그리기 갱신
			if (index == 0)
				return;

			controls[index].Foreground = Brushes.Black;
			controls[index].Background = Brushes.White;
		}

		private void RenderInitialize()
		{
			// 그리기 초기화
			if (index >= 1 && index <= 4)
			{
				controls[index].Foreground = Brushes.White;
				controls[index].Background = Brushes.Black;
			}
		}

		private void Window_KeyDown(object sender, KeyEventArgs e)
		{
			RenderUpdate();
		}

		private void PB0_KeyDown(object sender, KeyEventArgs e)
		{
			RenderInitialize();

			if (e.Key == Key.Tab)
			{
				index = 1;
				passwordBox1.Focusable = false;
				controls[index].Focus();
			}
			else if (e.Key == Key.Escape)
			{
				passwordBox1.Clear();
			}
			else if (e.Key == Key.Enter)
			{
				Login();
			}
		}

		private void label1_KeyDown(object sender, KeyEventArgs e)
		{
			RenderInitialize();

			if (e.Key == Key.Tab || e.Key == Key.Right)
			{
				index++;
				controls[index].Focus();
			}
			else if (e.Key == Key.Enter)
			{
				MessageBox.Show(passwordBox1.Password, "입력한 비밀번호를 확인하세요", MessageBoxButton.OK, MessageBoxImage.Information);
			}
			else if (e.Key == Key.Left)
			{
				index--;
				controls[index].Focusable = true;
				controls[index].Focus();
			}
		}

		// 비밀번호 수정
		private void Label2_KeyDown(object sender, KeyEventArgs e)
		{
			RenderInitialize();

			if (e.Key == Key.Tab || e.Key == Key.Right)
			{
				index++;
				controls[index].Focus();
			}
			else if (e.Key == Key.Enter)
			{
				UpdatePassword();
			}
			else if (e.Key == Key.Left)
			{
				index--;
				controls[index].Focus();
			}
		}

		// 로그인
		private void label3_KeyDown(object sender, KeyEventArgs e)
		{
			RenderInitialize();

			if (e.Key == Key.Tab || e.Key == Key.Right)
			{
				index++;
				controls[index].Focus();
			}
			else if (e.Key == Key.Enter)
			{
				Login();
			}
			else if (e.Key == Key.Left)
			{
				index--;
				controls[index].Focus();
			}
		}

		// 작업 종료
		private void label4_KeyDown(object sender, KeyEventArgs e)
		{
			RenderInitialize();

			if (e.Key == Key.Tab || e.Key == Key.Right)
			{
				index = 0;
				controls[index].Focusable = true;
				controls[index].Focus();
			}
			else if (e.Key == Key.Enter)
			{
				Close();
			}
			else if (e.Key == Key.Left)
			{
				index--;
				controls[index].Focus();
			}
		}

		private void Window_Loaded(object sender, RoutedEventArgs e)
		{
			passwordBox1.Focus();
		}

		private void Login()
		{
			// 비밀번호 수정 중이었다면 취소
			passwordStep = 0;
			previousPassword = newPassword = "";

			try
			{
				OpenConnection(passwordBox1.Password);
				DB.Initialize();
				new MenuWindow.MenuWindow().Show();
				Close();
			}
			catch (SQLiteException ex)
			{
				DB.Conn?.Close();
				Console.WriteLine(ex);
				MessageBox.Show("비밀번호가 잘못되었습니다.", "로그인 오류", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}

		private static void OpenConnection(string password)
		{
			// DB 폴더(C:\동진화장품)가 없으면 SQLite가 파일을 못 만들어 "비밀번호 오류"로 보였다
			System.IO.Directory.CreateDirectory(App.folderPath);

			DB.Conn?.Close();
			var options = new SQLiteConnectionString(App.databasePath, false, key: password);
			DB.Conn = new SQLiteConnection(options);
			DB.Conn.CreateTable<TEST>();
		}

		// PRAGMA는 매개변수 바인딩이 안 되므로 작은따옴표를 두 번 써서 문자열로 넣는다
		private static string QuoteSqlString(string value)
		{
			return "'" + value.Replace("'", "''") + "'";
		}

		// 비밀번호 수정 단계: 0 = 지금 비밀번호 확인 전, 1 = 새 비밀번호 입력, 2 = 새 비밀번호 한 번 더 입력
		int passwordStep = 0;
		string previousPassword = "";
		string newPassword = "";

		private void FocusPasswordBox()
		{
			passwordBox1.Clear();
			RenderInitialize();
			index = 0;
			controls[index].Focusable = true;
			controls[index].Focus();
		}

		/// <summary>
		/// 예전에는 새 비밀번호를 한 번만 받아 바로 바꿔서, 오타가 나면 DB를 다시 열 수 없었다.
		/// 이제 두 번 입력해 같을 때만 바꾸고, 바꾼 뒤 새 비밀번호로 다시 열어 확인한다.
		/// </summary>
		private void UpdatePassword()
		{
			if (passwordStep == 0)
			{
				try
				{
					OpenConnection(passwordBox1.Password);
				}
				catch (SQLiteException ex)
				{
					DB.Conn?.Close();
					Console.WriteLine(ex);
					MessageBox.Show("비밀번호가 잘못되었습니다.", "로그인 오류", MessageBoxButton.OK, MessageBoxImage.Error);
					return;
				}

				previousPassword = passwordBox1.Password;
				passwordStep = 1;
				MessageBox.Show("비밀번호가 확인되었습니다. 새 비밀번호를 입력 후 [비밀번호 수정]을 다시 누르세요.", "비밀번호 수정", MessageBoxButton.OK, MessageBoxImage.Information);
				FocusPasswordBox();
				return;
			}

			if (passwordStep == 1)
			{
				if (passwordBox1.Password.Length == 0)
				{
					MessageBox.Show("새 비밀번호를 입력하세요.", "비밀번호 수정", MessageBoxButton.OK, MessageBoxImage.Warning);
					FocusPasswordBox();
					return;
				}

				newPassword = passwordBox1.Password;
				passwordStep = 2;
				MessageBox.Show("확인을 위해 새 비밀번호를 한 번 더 입력 후 [비밀번호 수정]을 다시 누르세요.", "비밀번호 수정", MessageBoxButton.OK, MessageBoxImage.Information);
				FocusPasswordBox();
				return;
			}

			// passwordStep == 2
			if (passwordBox1.Password != newPassword)
			{
				passwordStep = 1;
				newPassword = "";
				MessageBox.Show("두 번 입력한 새 비밀번호가 다릅니다. 새 비밀번호를 다시 입력하세요.", "비밀번호 수정", MessageBoxButton.OK, MessageBoxImage.Warning);
				FocusPasswordBox();
				return;
			}

			try
			{
				OpenConnection(previousPassword);
				// 새 SQLCipher는 rekey 결과로 "ok" 한 줄을 돌려주므로 Execute가 아닌 ExecuteScalar로 실행
				DB.Conn.ExecuteScalar<string>($"PRAGMA rekey = {QuoteSqlString(newPassword)};");

				// 정말 바뀌었는지 새 비밀번호로 다시 열어 본다
				OpenConnection(newPassword);
				DB.Conn.Close();

				MessageBox.Show("비밀번호가 바뀌었습니다. 새 비밀번호로 로그인하세요.", "비밀번호 수정 완료", MessageBoxButton.OK, MessageBoxImage.Information);
			}
			catch (SQLiteException ex)
			{
				DB.Conn?.Close();
				Console.WriteLine(ex);
				MessageBox.Show("비밀번호를 바꾸지 못했습니다. 이전 비밀번호로 로그인해 보세요.", "비밀번호 수정 오류", MessageBoxButton.OK, MessageBoxImage.Error);
			}

			passwordStep = 0;
			previousPassword = newPassword = "";
			FocusPasswordBox();
		}
	}
}