using HelpDesk.Data;
using HelpDesk.Helpers;
using HelpDesk.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HelpDesk.Views
{
    public partial class MainWindow : Window
    {
        private List<Ticket> tickets;

        public MainWindow()
        {
            InitializeComponent();

            CurrentDateTextBlock.Text = "Сегодня: " + DateTime.Now.ToString("dd.MM.yyyy");

            SafeLoadTickets();
            LoadStatuses();
            ShowCurrentUser();
            ApplyRolePermissions();
        }

        private void ShowCurrentUser()
        {
            if (UserSession.CurrentUser == null)
            {
                CurrentUserTextBlock.Text = "Пользователь: не определён";
                return;
            }

            CurrentUserTextBlock.Text =
                "Пользователь: " +
                UserSession.CurrentUser.FullName +
                " (" + UserSession.CurrentUser.RoleName + ")";
        }

        private void ApplyRolePermissions()
        {
            if (UserSession.CurrentUser == null)
                return;

            bool isAdmin =
                UserSession.CurrentUser.RoleName == "Администратор";

            // Учебное правило: удалять заявки может только администратор.
            DeleteTicketButton.IsEnabled = isAdmin;
        }

        private void TestDatabaseConnection()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    MessageBox.Show(
                        "Подключение к базе данных выполнено успешно.",
                        "HelpDesk",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка подключения к SQL Server:\n" + ex.Message,
                    "HelpDesk",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void SafeLoadTickets()
        {
            try
            {
                LoadTickets();
            }
            catch (SqlException ex)
            {
                tickets = new List<Ticket>();
                TicketsDataGrid.ItemsSource = null;
                UpdateTicketsCount(0);

                MessageBox.Show(
                    "Не удалось загрузить заявки из базы данных.\n\n" +
                    "Проверьте SQL Server, имя базы и строку подключения.\n\n" +
                    ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadTickets()
        {
            tickets = new List<Ticket>();

            string sql = @"
                SELECT
                    t.Id,
                    t.UserId,
                    t.CategoryId,
                    c.Name AS Category,
                    t.Description,
                    t.PriorityId,
                    p.Name AS Priority,
                    t.StatusId,
                    s.Name AS Status,
                    t.AssignedUserId,
                    t.CreatedAt,
                    t.UpdatedAt
                FROM Tickets t
                INNER JOIN Categories c ON t.CategoryId = c.Id
                INNER JOIN Priorities p ON t.PriorityId = p.Id
                INNER JOIN Statuses s ON t.StatusId = s.Id
                ORDER BY t.Id DESC;";

            using (SqlConnection connection = Database.GetConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Ticket ticket = new Ticket
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            UserId = Convert.ToInt32(reader["UserId"]),
                            CategoryId = Convert.ToInt32(reader["CategoryId"]),
                            Category = reader["Category"].ToString(),
                            Description = reader["Description"].ToString(),
                            PriorityId = Convert.ToInt32(reader["PriorityId"]),
                            Priority = reader["Priority"].ToString(),
                            StatusId = Convert.ToInt32(reader["StatusId"]),
                            Status = reader["Status"].ToString(),
                            CreatedAt = Convert.ToDateTime(reader["CreatedAt"])
                        };

                        if (reader["AssignedUserId"] != DBNull.Value)
                        {
                            ticket.AssignedUserId = Convert.ToInt32(reader["AssignedUserId"]);
                        }

                        if (reader["UpdatedAt"] != DBNull.Value)
                        {
                            ticket.UpdatedAt = Convert.ToDateTime(reader["UpdatedAt"]);
                        }

                        tickets.Add(ticket);
                    }
                }
            }

            TicketsDataGrid.ItemsSource = tickets;
            UpdateTicketsCount(tickets.Count);
        }

        private void LoadStatuses()
        {
            StatusComboBox.Items.Clear();
            StatusComboBox.Items.Add("Все");

            string sql = "SELECT Name FROM Statuses ORDER BY Id";

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    connection.Open();

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            StatusComboBox.Items.Add(reader["Name"].ToString());
                        }
                    }
                }
            }
            catch (SqlException)
            {
                // При недоступной БД оставляем только пункт "Все", не завершая приложение аварийно.
            }

            StatusComboBox.SelectedIndex = 0;
        }

        // Поиск и фильтр работают совместно: заявка должна подойти под оба условия.
        private void ApplyFilters()
        {
            // Событие SelectionChanged срабатывает ещё во время InitializeComponent(),
            // когда список заявок не создан.
            if (tickets == null)
            {
                return;
            }

            string searchText = SearchTextBox.Text.Trim().ToLower();

            string selectedStatus = "Все";
            ComboBoxItem statusItem = StatusComboBox.SelectedItem as ComboBoxItem;
            if (statusItem != null && statusItem.Content != null)
            {
                selectedStatus = statusItem.Content.ToString();
            }
            else if (StatusComboBox.SelectedItem != null)
            {
                selectedStatus = StatusComboBox.SelectedItem.ToString();
            }

            var result = tickets
                .Where(ticket =>
                    (selectedStatus == "Все" || ticket.Status == selectedStatus) &&
                    (searchText == "" ||
                        ticket.Description.ToLower().Contains(searchText) ||
                        ticket.Category.ToLower().Contains(searchText) ||
                        ticket.Status.ToLower().Contains(searchText)))
                .ToList();

            TicketsDataGrid.ItemsSource = result;
            UpdateTicketsCount(result.Count);
        }

        private void UpdateTicketsCount(int count)
        {
            TicketsCountTextBlock.Text = "Заявок: " + count;
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void StatusComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ResetFilterButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();

            if (StatusComboBox.Items.Count > 0)
            {
                StatusComboBox.SelectedIndex = 0;
            }

            if (tickets != null)
            {
                TicketsDataGrid.ItemsSource = tickets;
                UpdateTicketsCount(tickets.Count);
            }
        }

        private void AddTicketButton_Click(object sender, RoutedEventArgs e)
        {
            TicketCreateWindow window = new TicketCreateWindow();
            window.Owner = this;
            window.ShowDialog();
        }

        private void EditTicketButton_Click(object sender, RoutedEventArgs e)
        {
            if (TicketsDataGrid.SelectedItem == null)
            {
                MessageBox.Show(
                    "Сначала выберите заявку.",
                    "Редактирование",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            Ticket selectedTicket =
                TicketsDataGrid.SelectedItem as Ticket;

            if (selectedTicket == null)
            {
                MessageBox.Show(
                    "Не удалось получить данные выбранной заявки.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return;
            }

            TicketEditWindow window =
                new TicketEditWindow(selectedTicket);

            window.Owner = this;

            bool? result = window.ShowDialog();

            if (result == true)
            {
                TicketsDataGrid.Items.Refresh();

                // Заново применяем поиск и фильтр, чтобы список и счётчик соответствовали изменениям.
                ApplyFilters();
            }
        }

        // Двойной щелчок по строке таблицы открывает редактирование заявки.
        private void TicketRow_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            EditTicketButton_Click(sender, e);
        }

        private void DeleteTicketButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверяем наличие выбранной строки
            if (TicketsDataGrid.SelectedItem == null)
            {
                MessageBox.Show(
                    "Выберите заявку для удаления.",
                    "Удаление",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // Просим подтверждение
            MessageBoxResult result =
                MessageBox.Show(
                    "Вы действительно хотите удалить выбранную заявку?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                MessageBox.Show(
                    "На следующих занятиях здесь будет выполняться " +
                    "удаление записи из MS SQL Server.",
                    "HelpDesk",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result =
                MessageBox.Show(
                    "Выйти из учётной записи?",
                    "HelpDesk",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            UserSession.End();

            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }
    }
}
