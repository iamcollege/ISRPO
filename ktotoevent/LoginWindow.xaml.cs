using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using ktotoevent.entity;

namespace ktotoevent
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            Loaded += (sender, args) => LoginBox.Focus();
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) LoginButton_Click(sender, e);
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            if (string.IsNullOrWhiteSpace(LoginBox.Text) || string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                ErrorText.Text = "Введите логин и пароль.";
                return;
            }

            try
            {
                using (var db = new ktotoeventEntities())
                {
                    var staff = db.Staff.FirstOrDefault(x => x.LGN == LoginBox.Text.Trim() && x.Pass == PasswordBox.Password);
                    if (staff == null)
                    {
                        ErrorText.Text = "Неверный логин или пароль.";
                        PasswordBox.Clear();
                        return;
                    }
                }

                var mainWindow = new MainWindow();
                Application.Current.MainWindow = mainWindow;
                mainWindow.Show();
                Close();
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось подключиться к базе: " + ex.Message;
            }
        }
    }
}
