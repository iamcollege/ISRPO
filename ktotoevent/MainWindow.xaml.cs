using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ktotoevent.entity;

namespace ktotoevent
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private ktotoeventEntities db = new ktotoeventEntities();
        private Staff currentUser;
        private Section currentSection = Section.Dashboard;
        private enum Section { Dashboard, Concerts, Artists, Users, Resources, Payroll }

        public MainWindow()
        {
            InitializeComponent();
            if (!Authenticate())
            {
                Dispatcher.BeginInvoke(new Action(Close));
                return;
            }
            ApplyRoleRestrictions();
            Loaded += (sender, args) => ShowDashboard();
        }

        private bool PayrollAllowed
        {
            get
            {
                int? role = currentUser != null && currentUser.Posts != null ? currentUser.Posts.Rol : (int?)null;
                return role == 1 || role == 2;
            }
        }

        private void ApplyRoleRestrictions()
        {
            bool allowed = PayrollAllowed;
            PayrollNavButton.Visibility = allowed ? Visibility.Visible : Visibility.Collapsed;
            PayrollCard.Visibility = allowed ? Visibility.Visible : Visibility.Collapsed;
            PayrollCardBorder.Visibility = allowed ? Visibility.Visible : Visibility.Collapsed;
            PayrollCardColumn.Width = allowed ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        }

        private bool Authenticate()
        {
            var dialog = new LoginDialog();
            if (dialog.ShowDialog() != true) return false;
            try
            {
                currentUser = db.Staff.Include(x => x.Posts).FirstOrDefault(x => x.LGN == dialog.Login && x.Pass == dialog.Password);
                return currentUser != null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подключиться к базе:\n" + ex.Message, "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }

        private void ShowDashboard()
        {
            currentSection = Section.Dashboard;
            PageKicker.Text = "ОБЗОР";
            PageTitle.Text = "Дашборд";
            ViewButton.Visibility = Visibility.Collapsed;
            DashboardPanel.Visibility = Visibility.Visible;
            ContentPanel.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Collapsed;
            try
            {
                EventsCount.Text = db.Sobytie.Count().ToString();
                StaffCount.Text = db.Staff.Count().ToString();
                ResourcesCount.Text = db.Warehouse.Count().ToString();
                if (PayrollAllowed) PayrollTotal.Text = db.ZP.Select(x => (decimal?)((x.Oklad ?? 0) + (x.Prem ?? 0))).Sum().GetValueOrDefault().ToString("N0") + " ₽";
                ConnectionStatus.Text = "● база подключена";
                ConnectionStatus.Foreground = new SolidColorBrush(Color.FromRgb(55, 155, 94));
            }
            catch (Exception ex) { ShowError("Не удалось загрузить данные базы", ex); }
        }

        private void ShowSection(Section section)
        {
            if (section == Section.Payroll && !PayrollAllowed) { ShowDashboard(); return; }
            currentSection = section;
            DashboardPanel.Visibility = Visibility.Collapsed;
            ContentPanel.Visibility = Visibility.Visible;
            EmptyState.Visibility = Visibility.Collapsed;
            SearchBox.Text = "";
            ViewButton.Visibility = section == Section.Artists ? Visibility.Visible : Visibility.Collapsed;
            PageKicker.Text = section == Section.Payroll ? "УЧЕТ" : "РАБОЧИЙ СТОЛ";
            PageTitle.Text = GetSectionTitle(section);
            MainGrid.Columns.Clear();
            if (section == Section.Concerts) LoadConcerts();
            else if (section == Section.Artists) LoadArtists();
            else if (section == Section.Users) LoadUsers();
            else if (section == Section.Resources) LoadResources();
            else LoadPayroll();
        }

        private string GetSectionTitle(Section section)
        {
            switch (section)
            {
                case Section.Concerts: return "Концерты";
                case Section.Artists: return "Команда";
                case Section.Users: return "Пользователи";
                case Section.Resources: return "Оборудование";
                default: return "Выплаты";
            }
        }

        private void LoadUsers()
        {
            MainGrid.Columns.Add(Column("ID", "ID", 55));
            MainGrid.Columns.Add(Column("Организация", "OrgName", 1));
            MainGrid.Columns.Add(Column("ИНН", "INN", 150));
            MainGrid.Columns.Add(Column("Телефон", "Phone", 170));
            MainGrid.Columns.Add(Column("E-mail", "Mail", 220));
            var data = db.Useri.ToList().Select(x => new UserRow { Entity = x, ID = x.ID, OrgName = x.OrgName ?? "—", INN = x.INN ?? "—", Phone = x.Phone ?? "—", Mail = x.Mail ?? "—" }).ToList();
            MainGrid.ItemsSource = data;
            UpdateEmptyState(data.Count);
        }

        private void LoadConcerts()
        {
            MainGrid.Columns.Add(Column("ID", "ID", 55));
            MainGrid.Columns.Add(Column("Название", "Nazv", 1));
            MainGrid.Columns.Add(Column("Дата", "DateText", 150));
            MainGrid.Columns.Add(Column("Статус", "StatusText", 150));
            MainGrid.Columns.Add(Column("Создал", "CreatorText", 180));
            MainGrid.Columns.Add(Column("Менеджер", "ManagerText", 180));
            var data = db.Sobytie.Include(x => x.Statuses).Include(x => x.Useri).Include(x => x.Staff).ToList().Select(x => new ConcertRow { Entity = x, ID = x.ID, Nazv = x.Nazv, DateText = x.Chislo.HasValue ? x.Chislo.Value.ToString("dd.MM.yyyy") : "—", StatusText = x.Statuses == null ? "Без статуса" : x.Statuses.Nazv, CreatorText = x.Useri == null ? "—" : x.Useri.OrgName, ManagerText = x.Staff == null ? "—" : (x.Staff.SName + " " + x.Staff.FName).Trim() }).ToList();
            MainGrid.ItemsSource = data;
            UpdateEmptyState(data.Count);
        }

        private void LoadArtists()
        {
            MainGrid.Columns.Add(Column("ID", "ID", 55));
            MainGrid.Columns.Add(Column("Имя", "FullName", 1));
            MainGrid.Columns.Add(Column("E-mail", "Mail", 220));
            MainGrid.Columns.Add(Column("Должность", "PostText", 180));
            var data = db.Staff.Include(x => x.Posts).ToList().Select(x => new ArtistRow { Entity = x, ID = x.ID, FullName = (x.SName + " " + x.FName + " " + (x.MName ?? "")).Trim(), Mail = x.Mail ?? "—", PostText = x.Posts == null ? "—" : x.Posts.Dolz }).ToList();
            MainGrid.ItemsSource = data;
            UpdateEmptyState(data.Count);
        }

        private void LoadResources()
        {
            MainGrid.Columns.Add(Column("ID", "ID", 55));
            MainGrid.Columns.Add(Column("Модель / название", "Model", 1));
            MainGrid.Columns.Add(Column("Марка", "MarkText", 180));
            MainGrid.Columns.Add(Column("Количество", "Quantity", 120));
            var data = db.Warehouse.Include(x => x.Marks).ToList().Select(x => new ResourceRow { Entity = x, ID = x.ID, Model = x.Model ?? "Без названия", MarkText = x.Marks == null ? "—" : x.Marks.Nazv, Quantity = x.Kol.GetValueOrDefault() }).ToList();
            MainGrid.ItemsSource = data;
            UpdateEmptyState(data.Count);
        }

        private void LoadPayroll()
        {
            MainGrid.Columns.Add(Column("ID", "ID", 55));
            MainGrid.Columns.Add(Column("Сотрудник", "StaffText", 1));
            MainGrid.Columns.Add(Column("Месяц", "Month", 100));
            MainGrid.Columns.Add(Column("Оклад", "SalaryText", 130));
            MainGrid.Columns.Add(Column("Премия", "BonusText", 130));
            var data = db.ZP.Include(x => x.Staff).ToList().Select(x => new PayrollRow { Entity = x, ID = x.ID, StaffText = x.Staff == null ? "—" : (x.Staff.SName + " " + x.Staff.FName), Month = x.Mes.GetValueOrDefault().ToString(), SalaryText = (x.Oklad ?? 0).ToString("N0") + " ₽", BonusText = (x.Prem ?? 0).ToString("N0") + " ₽" }).ToList();
            MainGrid.ItemsSource = data;
            UpdateEmptyState(data.Count);
        }

        private DataGridTextColumn Column(string header, string binding, double width)
        {
            var column = new DataGridTextColumn { Header = header, Binding = new System.Windows.Data.Binding(binding) };
            column.Width = width == 1 ? new DataGridLength(1, DataGridLengthUnitType.Star) : new DataGridLength(width);
            return column;
        }

        private void UpdateEmptyState(int count) { EmptyState.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed; }
        private void RefreshButton_Click(object sender, RoutedEventArgs e) { if (currentSection == Section.Dashboard) ShowDashboard(); else ShowSection(currentSection); }
        private void DashboardButton_Click(object sender, RoutedEventArgs e) { ShowDashboard(); }
        private void ConcertsButton_Click(object sender, RoutedEventArgs e) { ShowSection(Section.Concerts); }
        private void ArtistsButton_Click(object sender, RoutedEventArgs e) { ShowSection(Section.Artists); }
        private void ResourcesButton_Click(object sender, RoutedEventArgs e) { ShowSection(Section.Resources); }
        private void UsersButton_Click(object sender, RoutedEventArgs e) { ShowSection(Section.Users); }
        private void PayrollButton_Click(object sender, RoutedEventArgs e) { if (PayrollAllowed) ShowSection(Section.Payroll); }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (MainGrid.ItemsSource == null) return;
            string query = SearchBox.Text.Trim().ToLowerInvariant();
            if (currentSection == Section.Concerts) LoadConcertsFiltered(query);
            else if (currentSection == Section.Artists) LoadArtistsFiltered(query);
            else if (currentSection == Section.Users) LoadUsersFiltered(query);
            else if (currentSection == Section.Resources) LoadResourcesFiltered(query);
            else if (currentSection == Section.Payroll) LoadPayrollFiltered(query);
        }

        private void LoadConcertsFiltered(string q) { var rows = db.Sobytie.Include(x => x.Statuses).Include(x => x.Useri).Include(x => x.Staff).ToList().Where(x => string.IsNullOrEmpty(q) || (x.Nazv ?? "").ToLowerInvariant().Contains(q)).Select(x => new ConcertRow { Entity = x, ID = x.ID, Nazv = x.Nazv, DateText = x.Chislo.HasValue ? x.Chislo.Value.ToString("dd.MM.yyyy") : "—", StatusText = x.Statuses == null ? "Без статуса" : x.Statuses.Nazv, CreatorText = x.Useri == null ? "—" : x.Useri.OrgName, ManagerText = x.Staff == null ? "—" : (x.Staff.SName + " " + x.Staff.FName).Trim() }).ToList(); MainGrid.ItemsSource = rows; UpdateEmptyState(rows.Count); }
        private void LoadArtistsFiltered(string q) { var rows = db.Staff.Include(x => x.Posts).ToList().Where(x => string.IsNullOrEmpty(q) || (x.SName + " " + x.FName + " " + x.Mail).ToLowerInvariant().Contains(q)).Select(x => new ArtistRow { Entity = x, ID = x.ID, FullName = (x.SName + " " + x.FName + " " + (x.MName ?? "")).Trim(), Mail = x.Mail ?? "—", PostText = x.Posts == null ? "—" : x.Posts.Dolz }).ToList(); MainGrid.ItemsSource = rows; UpdateEmptyState(rows.Count); }
        private void LoadUsersFiltered(string q) { var rows = db.Useri.ToList().Where(x => string.IsNullOrEmpty(q) || (x.OrgName + " " + x.INN + " " + x.Mail).ToLowerInvariant().Contains(q)).Select(x => new UserRow { Entity = x, ID = x.ID, OrgName = x.OrgName ?? "—", INN = x.INN ?? "—", Phone = x.Phone ?? "—", Mail = x.Mail ?? "—" }).ToList(); MainGrid.ItemsSource = rows; UpdateEmptyState(rows.Count); }
        private void LoadResourcesFiltered(string q) { var rows = db.Warehouse.Include(x => x.Marks).ToList().Where(x => string.IsNullOrEmpty(q) || (x.Model ?? "").ToLowerInvariant().Contains(q)).Select(x => new ResourceRow { Entity = x, ID = x.ID, Model = x.Model ?? "Без названия", MarkText = x.Marks == null ? "—" : x.Marks.Nazv, Quantity = x.Kol.GetValueOrDefault() }).ToList(); MainGrid.ItemsSource = rows; UpdateEmptyState(rows.Count); }
        private void LoadPayrollFiltered(string q) { var rows = db.ZP.Include(x => x.Staff).ToList().Where(x => string.IsNullOrEmpty(q) || (x.Staff == null ? "" : x.Staff.SName + " " + x.Staff.FName).ToLowerInvariant().Contains(q)).Select(x => new PayrollRow { Entity = x, ID = x.ID, StaffText = x.Staff == null ? "—" : x.Staff.SName + " " + x.Staff.FName, Month = x.Mes.GetValueOrDefault().ToString(), SalaryText = (x.Oklad ?? 0).ToString("N0") + " ₽", BonusText = (x.Prem ?? 0).ToString("N0") + " ₽" }).ToList(); MainGrid.ItemsSource = rows; UpdateEmptyState(rows.Count); }

        private void ShowError(string message, Exception ex) { ConnectionStatus.Text = "● ошибка базы"; ConnectionStatus.Foreground = Brushes.IndianRed; MessageBox.Show(message + ":\n" + ex.Message, "KONTRAKT", MessageBoxButton.OK, MessageBoxImage.Warning); }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (currentSection == Section.Concerts) { var f = new PromptDialog("Новый концерт", "Название", "Дата"); f.AddChoice("Создатель / организация", db.Useri.OrderBy(x => x.OrgName).ToList().Select(x => new ChoiceItem { Id = x.ID, Name = x.OrgName })); f.AddChoice("Статус", db.Statuses.OrderBy(x => x.Nazv).ToList().Select(x => new ChoiceItem { Id = x.ID, Name = x.Nazv })); f.AddChoice("Менеджер", db.Staff.OrderBy(x => x.SName).ThenBy(x => x.FName).ToList().Select(x => new ChoiceItem { Id = x.ID, Name = (x.SName + " " + x.FName).Trim() })); if (f.ShowDialog() != true) return; DateTime date; int creator, status, manager; DateTime.TryParse(f.Value("Дата"), out date); int.TryParse(f.Value("Создатель / организация"), out creator); int.TryParse(f.Value("Статус"), out status); int.TryParse(f.Value("Менеджер"), out manager); if (creator == 0) { MessageBox.Show("Выберите организацию-создателя.", "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Information); return; } db.Sobytie.Add(new Sobytie { Nazv = f.Value("Название"), Chislo = date == default(DateTime) ? DateTime.Today : date, Creator = creator, Manager = manager == 0 ? (int?)null : manager, Stat = status == 0 ? (int?)null : status }); }
                else if (currentSection == Section.Artists) { var f = new PromptDialog("Новый сотрудник", "Фамилия", "Имя", "Отчество", "E-mail", "Логин", "Пароль"); f.AddChoice("Должность", db.Posts.OrderBy(x => x.Dolz).ToList().Select(x => new ChoiceItem { Id = x.ID, Name = x.Dolz })); if (f.ShowDialog() != true) return; int post; int.TryParse(f.Value("Должность"), out post); if (string.IsNullOrWhiteSpace(f.Value("Логин")) || string.IsNullOrWhiteSpace(f.Value("Пароль"))) { MessageBox.Show("Для сотрудника необходимо указать логин и пароль.", "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Information); return; }
                    string login = f.Value("Логин");
                    if (db.Staff.Any(x => x.LGN == login)) { MessageBox.Show("Такой логин уже используется.", "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                    db.Staff.Add(new Staff { SName = f.Value("Фамилия"), FName = f.Value("Имя"), MName = f.Value("Отчество"), Mail = f.Value("E-mail"), LGN = login, Pass = f.Value("Пароль"), Post = post == 0 ? (int?)null : post }); }
                else if (currentSection == Section.Users) { var f = new PromptDialog("Новый пользователь", "Организация", "ИНН", "Телефон", "E-mail"); if (f.ShowDialog() != true) return; db.Useri.Add(new Useri { OrgName = f.Value("Организация"), INN = f.Value("ИНН"), Phone = f.Value("Телефон"), Mail = f.Value("E-mail") }); }
                else if (currentSection == Section.Resources) { var f = new PromptDialog("Новое оборудование", "Название / модель", "Количество"); if (f.ShowDialog() != true) return; int quantity; int.TryParse(f.Value("Количество"), out quantity); db.Warehouse.Add(new Warehouse { Model = f.Value("Название / модель"), Kol = quantity }); }
                else { var f = new PromptDialog("Новая выплата", "ID сотрудника", "Месяц", "Оклад", "Премия"); if (f.ShowDialog() != true) return; int staff, month; decimal salary, bonus; int.TryParse(f.Value("ID сотрудника"), out staff); int.TryParse(f.Value("Месяц"), out month); decimal.TryParse(f.Value("Оклад"), out salary); decimal.TryParse(f.Value("Премия"), out bonus); db.ZP.Add(new ZP { ID_Staff = staff, Mes = month, Oklad = salary, Prem = bonus }); }
                db.SaveChanges(); ShowSection(currentSection);
            }
            catch (Exception ex) { ShowError("Не удалось сохранить запись", ex); }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainGrid.SelectedItem == null || MessageBox.Show("Удалить выбранную запись?", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            try { if (currentSection == Section.Concerts) db.Sobytie.Remove(((ConcertRow)MainGrid.SelectedItem).Entity); else if (currentSection == Section.Artists) db.Staff.Remove(((ArtistRow)MainGrid.SelectedItem).Entity); else if (currentSection == Section.Users) db.Useri.Remove(((UserRow)MainGrid.SelectedItem).Entity); else if (currentSection == Section.Resources) db.Warehouse.Remove(((ResourceRow)MainGrid.SelectedItem).Entity); else db.ZP.Remove(((PayrollRow)MainGrid.SelectedItem).Entity); db.SaveChanges(); ShowSection(currentSection); } catch (Exception ex) { ShowError("Не удалось удалить запись", ex); }
        }

        private void MainGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (MainGrid.SelectedItem == null) return;
            if (currentSection == Section.Concerts) { var r = (ConcertRow)MainGrid.SelectedItem; var f = new PromptDialog("Изменить концерт", "Название", "Дата"); f.AddChoice("Создатель / организация", db.Useri.OrderBy(x => x.OrgName).ToList().Select(x => new ChoiceItem { Id = x.ID, Name = x.OrgName })); f.AddChoice("Статус", db.Statuses.OrderBy(x => x.Nazv).ToList().Select(x => new ChoiceItem { Id = x.ID, Name = x.Nazv })); f.AddChoice("Менеджер", db.Staff.OrderBy(x => x.SName).ThenBy(x => x.FName).ToList().Select(x => new ChoiceItem { Id = x.ID, Name = (x.SName + " " + x.FName).Trim() })); f.SetValue("Название", r.Entity.Nazv); f.SetValue("Дата", r.Entity.Chislo.HasValue ? r.Entity.Chislo.Value.ToString("dd.MM.yyyy") : ""); f.SetChoiceValue("Создатель / организация", r.Entity.Creator.GetValueOrDefault().ToString()); f.SetChoiceValue("Статус", r.Entity.Stat.GetValueOrDefault().ToString()); f.SetChoiceValue("Менеджер", r.Entity.Manager.GetValueOrDefault().ToString()); if (f.ShowDialog() == true) { DateTime date; int creator, status, manager; r.Entity.Nazv = f.Value("Название"); if (DateTime.TryParse(f.Value("Дата"), out date)) r.Entity.Chislo = date; int.TryParse(f.Value("Создатель / организация"), out creator); int.TryParse(f.Value("Статус"), out status); int.TryParse(f.Value("Менеджер"), out manager); if (creator == 0) { MessageBox.Show("Выберите организацию-создателя.", "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Information); return; } r.Entity.Creator = creator; r.Entity.Stat = status == 0 ? (int?)null : status; r.Entity.Manager = manager == 0 ? (int?)null : manager; SaveAndReload(); } }
            else if (currentSection == Section.Artists) { var r = (ArtistRow)MainGrid.SelectedItem; var f = new PromptDialog("Изменить сотрудника", "Фамилия", "Имя", "Отчество", "E-mail", "Логин", "Пароль"); f.AddChoice("Должность", db.Posts.OrderBy(x => x.Dolz).ToList().Select(x => new ChoiceItem { Id = x.ID, Name = x.Dolz })); f.SetValue("Фамилия", r.Entity.SName); f.SetValue("Имя", r.Entity.FName); f.SetValue("Отчество", r.Entity.MName); f.SetValue("E-mail", r.Entity.Mail); f.SetValue("Логин", r.Entity.LGN); f.SetValue("Пароль", r.Entity.Pass); f.SetChoiceValue("Должность", r.Entity.Post.GetValueOrDefault().ToString()); if (f.ShowDialog() == true) { int post; string login = f.Value("Логин"); string password = f.Value("Пароль"); if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password)) { MessageBox.Show("Логин и пароль не могут быть пустыми.", "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Information); return; } if (db.Staff.Any(x => x.ID != r.Entity.ID && x.LGN == login)) { MessageBox.Show("Такой логин уже используется.", "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Warning); return; } r.Entity.SName = f.Value("Фамилия"); r.Entity.FName = f.Value("Имя"); r.Entity.MName = f.Value("Отчество"); r.Entity.Mail = f.Value("E-mail"); r.Entity.LGN = login; r.Entity.Pass = password; int.TryParse(f.Value("Должность"), out post); r.Entity.Post = post == 0 ? (int?)null : post; SaveAndReload(); } }
            else if (currentSection == Section.Users) { var r = (UserRow)MainGrid.SelectedItem; var f = new PromptDialog("Изменить пользователя", "Организация", "ИНН", "Телефон", "E-mail"); f.SetValue("Организация", r.Entity.OrgName); f.SetValue("ИНН", r.Entity.INN); f.SetValue("Телефон", r.Entity.Phone); f.SetValue("E-mail", r.Entity.Mail); if (f.ShowDialog() == true) { r.Entity.OrgName = f.Value("Организация"); r.Entity.INN = f.Value("ИНН"); r.Entity.Phone = f.Value("Телефон"); r.Entity.Mail = f.Value("E-mail"); SaveAndReload(); } }
            else if (currentSection == Section.Resources) { var r = (ResourceRow)MainGrid.SelectedItem; var f = new PromptDialog("Изменить оборудование", "Название / модель", "Количество"); f.SetValue("Название / модель", r.Entity.Model); f.SetValue("Количество", r.Entity.Kol.GetValueOrDefault().ToString()); if (f.ShowDialog() == true) { int quantity; int.TryParse(f.Value("Количество"), out quantity); r.Entity.Model = f.Value("Название / модель"); r.Entity.Kol = quantity; SaveAndReload(); } }
        }

        private void SaveAndReload() { try { db.SaveChanges(); ShowSection(currentSection); } catch (Exception ex) { ShowError("Не удалось сохранить изменения", ex); } }

        private class ConcertRow { public Sobytie Entity; public int ID { get; set; } public string Nazv { get; set; } public string DateText { get; set; } public string StatusText { get; set; } public string CreatorText { get; set; } public string ManagerText { get; set; } }
        private class ArtistRow { public Staff Entity; public int ID { get; set; } public string FullName { get; set; } public string Mail { get; set; } public string PostText { get; set; } }
        private class UserRow { public Useri Entity; public int ID { get; set; } public string OrgName { get; set; } public string INN { get; set; } public string Phone { get; set; } public string Mail { get; set; } }
        private class ResourceRow { public Warehouse Entity; public int ID { get; set; } public string Model { get; set; } public string MarkText { get; set; } public int Quantity { get; set; } }
        private class PayrollRow { public ZP Entity; public int ID { get; set; } public string StaffText { get; set; } public string Month { get; set; } public string SalaryText { get; set; } public string BonusText { get; set; } }

        private void ViewButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainGrid.SelectedItem == null) { MessageBox.Show("Выберите сотрудника.", "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            try
            {
                var r = (ArtistRow)MainGrid.SelectedItem;
                var card = new StaffCardWindow(
                    r.FullName,
                    r.Entity.DateBirth.HasValue ? r.Entity.DateBirth.Value.ToString("dd.MM.yyyy") : "—",
                    r.Entity.Mail ?? "—",
                    r.PostText,
                    r.Entity.LGN ?? "—");
                card.ShowDialog();
            }
            catch (Exception ex) { ShowError("Не удалось открыть карточку", ex); }
        }

        internal sealed class StaffCardWindow : Window
        {
            public StaffCardWindow(string fullName, string dateBirth, string mail, string post, string login)
            {
                Title = "ктотоэвент — карточка сотрудника";
                Width = 460;
                SizeToContent = SizeToContent.Height;
                ResizeMode = ResizeMode.NoResize;
                Background = Brushes.White;

                var panel = new StackPanel { Margin = new Thickness(28) };
                panel.Children.Add(new TextBlock { Text = "КАРТОЧКА СОТРУДНИКА", Foreground = new SolidColorBrush(Color.FromRgb(242, 122, 33)), FontSize = 12, FontWeight = FontWeights.Bold });
                panel.Children.Add(new TextBlock { Text = fullName, FontSize = 24, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 20) });

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                void AddRow(string label, string value)
                {
                    int row = grid.RowDefinitions.Count;
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    var lbl = new TextBlock { Text = label, Foreground = Brushes.Gray, FontSize = 13, Margin = new Thickness(0, 5, 0, 5) };
                    Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0);
                    var val = new TextBlock { Text = value ?? "—", FontSize = 13, Margin = new Thickness(16, 5, 0, 5), TextWrapping = TextWrapping.Wrap };
                    Grid.SetRow(val, row); Grid.SetColumn(val, 1);
                    grid.Children.Add(lbl); grid.Children.Add(val);
                }

                AddRow("ФИО", fullName);
                AddRow("Дата рождения", dateBirth);
                AddRow("Почта", mail);
                AddRow("Должность", post);
                AddRow("Логин", login);
                panel.Children.Add(grid);

                var close = new Button { Content = "Закрыть", Height = 38, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 24, 0, 0), Background = new SolidColorBrush(Color.FromRgb(242, 122, 33)), Foreground = Brushes.White, BorderBrush = Brushes.Transparent, Padding = new Thickness(16, 7, 16, 7) };
                close.Click += (s, e) => Close();
                panel.Children.Add(close);

                Content = panel;
            }
        }
    }

    internal sealed class LoginDialog : Window
    {
        private readonly TextBox login = new TextBox { Height = 34, Margin = new Thickness(0, 5, 0, 14), Padding = new Thickness(8, 6, 8, 4) };
        private readonly PasswordBox password = new PasswordBox { Height = 34, Margin = new Thickness(0, 5, 0, 20), Padding = new Thickness(8, 6, 8, 4) };
        public string Login { get { return login.Text.Trim(); } }
        public string Password { get { return password.Password; } }

        public LoginDialog()
        {
            Title = "ктотоэвент — вход"; Width = 380; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterScreen; ResizeMode = ResizeMode.NoResize; Background = Brushes.White;
            var panel = new StackPanel { Margin = new Thickness(28) };
            panel.Children.Add(new TextBlock { Text = "КТОТОЭВЕНТ", Foreground = new SolidColorBrush(Color.FromRgb(242, 122, 33)), FontSize = 12, FontWeight = FontWeights.Bold });
            panel.Children.Add(new TextBlock { Text = "Вход в систему", FontSize = 24, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 20) });
            panel.Children.Add(new TextBlock { Text = "Логин", Foreground = Brushes.Gray }); panel.Children.Add(login);
            panel.Children.Add(new TextBlock { Text = "Пароль", Foreground = Brushes.Gray }); panel.Children.Add(password);
            var enter = new Button { Content = "Войти", Height = 38, Background = new SolidColorBrush(Color.FromRgb(242, 122, 33)), Foreground = Brushes.White, BorderBrush = Brushes.Transparent }; enter.Click += (s, e) => { if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Password)) { MessageBox.Show("Введите логин и пароль.", "ктотоэвент", MessageBoxButton.OK, MessageBoxImage.Information); return; } DialogResult = true; }; panel.Children.Add(enter);
            Content = panel;
        }
    }

    internal sealed class PromptDialog : Window
    {
        private readonly Dictionary<string, TextBox> fields = new Dictionary<string, TextBox>();
        private readonly Dictionary<string, ComboBox> choices = new Dictionary<string, ComboBox>();
        public PromptDialog(string title, params string[] labels)
        {
            Title = title; Width = 380; SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterOwner; ResizeMode = ResizeMode.NoResize; Background = Brushes.White;
            var panel = new StackPanel { Margin = new Thickness(24) }; panel.Children.Add(new TextBlock { Text = title, FontSize = 21, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 18) });
            foreach (var label in labels) { panel.Children.Add(new TextBlock { Text = label, Foreground = Brushes.Gray, Margin = new Thickness(0, 5, 0, 4) }); var box = new TextBox { Height = 32, Padding = new Thickness(8, 6, 8, 4) }; fields.Add(label, box); panel.Children.Add(box); }
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) }; var cancel = new Button { Content = "Отмена", Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(0, 0, 8, 0) }; cancel.Click += (s, e) => { DialogResult = false; }; var save = new Button { Content = "Сохранить", Background = new SolidColorBrush(Color.FromRgb(242, 122, 33)), Foreground = Brushes.White, Padding = new Thickness(14, 7, 14, 7) }; save.Click += (s, e) => { DialogResult = true; }; buttons.Children.Add(cancel); buttons.Children.Add(save); panel.Children.Add(buttons); Content = panel;
        }
        public void AddChoice(string label, IEnumerable<ChoiceItem> items)
        {
            var panel = (StackPanel)Content;
            panel.Children.Insert(panel.Children.Count - 1, new TextBlock { Text = label, Foreground = Brushes.Gray, Margin = new Thickness(0, 5, 0, 4) });
            var combo = new ComboBox { Height = 32, Margin = new Thickness(0, 6, 0, 14), DisplayMemberPath = "Name", SelectedValuePath = "Id", ItemsSource = items.ToList() };
            choices.Add(label, combo); panel.Children.Insert(panel.Children.Count - 1, combo);
        }
        public string Value(string label) { return fields.ContainsKey(label) ? fields[label].Text.Trim() : (choices[label].SelectedValue == null ? "" : choices[label].SelectedValue.ToString()); }
        public void SetValue(string label, string value) { if (fields.ContainsKey(label)) fields[label].Text = value ?? ""; }
        public void SetChoiceValue(string label, string value) { if (choices.ContainsKey(label)) choices[label].SelectedValue = value; }
    }

    internal sealed class ChoiceItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
