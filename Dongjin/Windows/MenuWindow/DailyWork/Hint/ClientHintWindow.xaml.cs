using Dongjin.Classes;
using Dongjin.Table;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Dongjin.Windows.MenuWindow.DailyWork.Hint
{
	/// <summary>
	/// Interaction logic for ClientHintWindow.xaml
	/// </summary>
	public partial class ClientHintWindow : Window
	{
		private List<Client> _clients;

		public ClientHintWindow()
		{
			InitializeComponent();

			SearchTB.Focus();

			_clients = new List<Client>();

			ReadDatabase();
		}

		private void ReadDatabase()
		{
			DB.Conn.CreateTable<Client>();

			_clients = (DB.Conn.Table<Client>().ToList()).OrderBy(c => c.ClientCode).ToList();

			if (_clients != null)
			{
				ClientsListView.ItemsSource = _clients;
			}
		}

		private void SearchTB_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape && SearchTB.Text != "")
			{
				SearchTB.Text = "";
			}
			else if (e.Key == Key.Escape && SearchTB.Text == "")
			{
				Close();
			}
			else
			{
				var filteredList = _clients.Where(c => c.ClientCode.ToString().StartsWith(SearchTB.Text)
				|| c.ClientName.Contains(SearchTB.Text)
				);

				ClientsListView.ItemsSource = filteredList;
			}
		}

		// 예전에는 선택이 바뀌자마자 창이 닫혀서, 목록에서 ↓를 누르면 첫 항목이 바로 골라졌다.
		// 이제 마우스 클릭은 바로 고르고, 키보드는 ↑↓로 옮긴 뒤 Enter로 고른다.
		private void ClientsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (Mouse.LeftButton == MouseButtonState.Pressed)
				Choose(byKeyboard: false);
		}

		private void Choose(bool byKeyboard)
		{
			if (ClientsListView.SelectedItem is not Client selected)
				return;

			Dongjin.Windows.MenuWindow.DailyWork.TransactionWindow.returnClientCode
				= selected.ClientCode;
			if (byKeyboard)
				Bubble.bubble = true; // 고를 때 누른 Enter가 전표 화면에서 다시 처리되지 않게
			Close();
		}

		private void ClientsListView_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				e.Handled = true;
				Choose(byKeyboard: true);
			}
			else if (e.Key == Key.Escape)
			{
				e.Handled = true;
				SearchTB.Focus();
			}
		}

		// 검색칸에서 ↓ 또는 Enter: 목록으로 내려가 첫 항목 선택 (결과가 하나뿐이면 Enter로 바로 고름)
		private void SearchTB_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key != Key.Down && e.Key != Key.Enter)
				return;
			if (ClientsListView.Items.Count == 0)
				return;

			e.Handled = true;
			ClientsListView.SelectedIndex = 0;
			if (e.Key == Key.Enter && ClientsListView.Items.Count == 1)
			{
				Choose(byKeyboard: true);
				return;
			}
			ClientsListView.UpdateLayout();
			(ClientsListView.ItemContainerGenerator.ContainerFromIndex(0) as ListViewItem)?.Focus();
		}
	}
}
