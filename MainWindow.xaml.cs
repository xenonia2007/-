using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;


namespace APP_Shop_furniture
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // Тестовая БД
        private List<User> users = new();
        private User? currentUser;
        private string searchFilter = "";

        // Данные для капчи
        private BitmapImage[] imgs = new BitmapImage[4];
        private int[] order = { 0, 1, 2, 3 };
        private int selectedTile = -1;

        public MainWindow()
        {
            InitializeComponent();

            // Тестовые пользователи
            users.Add(new User { Login = "MISSKS", Password = "13MISS79", Role = Role.SuperUser });
            users.Add(new User { Login = "admin", Password = "admin", Role = Role.Admin });
            users.Add(new User { Login = "user", Password = "user", Role = Role.User });
            users.Add(new User { Login = "blocked", Password = "123", Role = Role.User, IsBlocked = true, FailCount = 3 });

            // Загрузка 4 фрагментов пазла из ресурсов
            for (int i = 0; i < 4; i++)
                imgs[i] = new BitmapImage(new Uri($"pack://application:,,,/Assets/{i + 1}.png"));

            ShufflePuzzle();
        }

        // ================= ЛОГИКА КАПЧИ =================
        private void ShufflePuzzle()
        {
            var rnd = new Random();
            do
            {
                order = order.OrderBy(x => rnd.Next()).ToArray();
            } while (IsPuzzleSolved());

            selectedTile = -1;
            UpdateTiles();
        }

        private bool IsPuzzleSolved() =>
            order[0] == 0 && order[1] == 1 && order[2] == 2 && order[3] == 3;

        private void UpdateTiles()
        {
            img0.Source = imgs[order[0]];
            img1.Source = imgs[order[1]];
            img2.Source = imgs[order[2]];
            img3.Source = imgs[order[3]];

            bool solved = IsPuzzleSolved();
            tbCaptchaStatus.Text = solved ? "Пазл собран верно! Проверка пройдена." : "Пазл не собран. Поменяйте фрагменты.";
            tbCaptchaStatus.Foreground = solved ? Brushes.ForestGreen : Brushes.DarkOrange;
        }

        private void Tile_Click(object sender, RoutedEventArgs e)
        {
            int pos = int.Parse(((Button)sender).Tag.ToString()!);

            if (selectedTile == -1)
            {
                selectedTile = pos;
                ((Button)sender).BorderBrush = Brushes.DodgerBlue;
                ((Button)sender).BorderThickness = new Thickness(2);
                return;
            }

            if (selectedTile != pos)
            {
                (order[selectedTile], order[pos]) = (order[pos], order[selectedTile]);
            }

            selectedTile = -1;
            // Сброс рамок
            btnTile0.BorderThickness = btnTile1.BorderThickness = btnTile2.BorderThickness = btnTile3.BorderThickness = new Thickness(0);
            UpdateTiles();
        }

        private void Shuffle_Click(object sender, RoutedEventArgs e) => ShufflePuzzle();

        // ================= ЛОГИКА АВТОРИЗАЦИИ =================
        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string pass = txtPass.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(pass))
            {
                MessageBox.Show("Заполните обязательные поля «Логин» и «Пароль» перед входом.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var user = users.FirstOrDefault(u => u.Login.Equals(login, StringComparison.OrdinalIgnoreCase));

                if (user != null && user.IsBlocked)
                {
                    MessageBox.Show("Вы заблокированы. Обратитесь к администратору",
                        "Блокировка учетной записи", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool ok = user != null && user.Password == pass && IsPuzzleSolved();

                if (!ok)
                {
                    if (user != null)
                    {
                        user.FailCount++;
                        if (user.FailCount >= 3)
                        {
                            user.IsBlocked = true;
                            MessageBox.Show("Вы заблокированы. Обратитесь к администратору",
                                "Блокировка учетной записи", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        else
                        {
                            string reason = !IsPuzzleSolved()
                                ? "Пазл собран неверно. Соберите изображение правильно и повторите попытку."
                                : "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные";

                            MessageBox.Show($"{reason}\nОсталось попыток: {3 - user.FailCount}",
                                "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    else
                    {
                        MessageBox.Show("Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные",
                            "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                    }

                    ShufflePuzzle();
                    return;
                }

                // Успешный вход
                user!.FailCount = 0;
                currentUser = user;
                MessageBox.Show("Вы успешно авторизовались", "Успешная авторизация",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                LoginPanel.Visibility = Visibility.Collapsed;
                txtPass.Clear();

                if (user.Role == Role.User)
                {
                    UserPanel.Visibility = Visibility.Visible;
                    tbUserWelcome.Text = $"Добро пожаловать, {user.Login}!";
                }
                else
                {
                    AdminPanel.Visibility = Visibility.Visible;
                    tbAdminTitle.Text = user.Role == Role.SuperUser
                        ? "Рабочий стол разработчика (SuperUser)"
                        : "Рабочий стол администратора";

                    SetupRoleCombo();
                    RefreshGrid();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка при авторизации: {ex.Message}",
                    "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ================= ЛОГИКА АДМИНИСТРАТОРА =================
        private void SetupRoleCombo()
        {
            cmbRole.Items.Clear();
            cmbRole.Items.Add("Пользователь");
            if (currentUser!.Role == Role.SuperUser)
            {
                cmbRole.Items.Add("Администратор");
                cmbRole.Items.Add("Разработчик");
            }
            cmbRole.SelectedIndex = 0;
        }

        private void RefreshGrid()
        {
            var filtered = string.IsNullOrEmpty(searchFilter)
                ? users
                : users.Where(u => u.Login.Contains(searchFilter, StringComparison.OrdinalIgnoreCase)).ToList();

            dgUsers.ItemsSource = null;
            dgUsers.ItemsSource = filtered;
            tbNoResults.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            searchFilter = txtSearch.Text.Trim();
            RefreshGrid();
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            RefreshGrid();
            if (dgUsers.Items.Count == 0)
            {
                MessageBox.Show("Пользователи по заданному запросу не найдены. Измените параметры поиска.",
                    "Результаты поиска", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void dgUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgUsers.SelectedItem is User u)
            {
                txtEditLogin.Text = u.Login;
                txtEditPass.Text = u.Password;
                cmbRole.SelectedItem = u.RoleName;
                chkBlocked.IsChecked = u.IsBlocked;
            }
        }

        private bool CanManage(User target) =>
            currentUser!.Role == Role.SuperUser || target.Role == Role.User;

        private Role ParseRole() => cmbRole.SelectedItem?.ToString() switch
        {
            "Администратор" => Role.Admin,
            "Разработчик" => Role.SuperUser,
            _ => Role.User
        };

        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            string login = txtEditLogin.Text.Trim();
            string pass = txtEditPass.Text;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(pass))
            {
                MessageBox.Show("Поля «Логин» и «Пароль» обязательны для заполнения.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (users.Any(u => u.Login.Equals(login, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show($"Пользователь с логином «{login}» уже существует в базе данных. Укажите другой логин.",
                    "Дублирование логина", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            users.Add(new User { Login = login, Password = pass, Role = ParseRole() });
            RefreshGrid();
            MessageBox.Show($"Новый пользователь «{login}» успешно добавлен.",
                "Пользователь создан", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SaveUser_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem is not User u)
            {
                MessageBox.Show("Выберите пользователя в таблице для редактирования.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (u == currentUser)
            {
                MessageBox.Show("Нельзя изменять данные текущей активной учетной записи.",
                    "Недопустимое действие", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!CanManage(u))
            {
                MessageBox.Show("Недостаточно прав для изменения данного пользователя. Администратор может редактировать только обычных пользователей.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string login = txtEditLogin.Text.Trim();
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(txtEditPass.Text))
            {
                MessageBox.Show("Поля «Логин» и «Пароль» не могут быть пустыми.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (users.Any(x => x != u && x.Login.Equals(login, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show($"Логин «{login}» уже занят другим пользователем.",
                    "Дублирование логина", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            u.Login = login;
            u.Password = txtEditPass.Text;
            u.Role = ParseRole();
            u.IsBlocked = chkBlocked.IsChecked == true;
            if (!u.IsBlocked) u.FailCount = 0;

            RefreshGrid();
            MessageBox.Show($"Данные пользователя «{login}» успешно обновлены.",
                "Изменения сохранены", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void UnblockUser_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem is not User u)
            {
                MessageBox.Show("Выберите пользователя в таблице для снятия блокировки.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (u == currentUser || !CanManage(u))
            {
                MessageBox.Show("Недостаточно прав для снятия блокировки с данного пользователя.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!u.IsBlocked)
            {
                MessageBox.Show("Выбранный пользователь не заблокирован.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            u.IsBlocked = false;
            u.FailCount = 0;
            RefreshGrid();
            MessageBox.Show($"Учетная запись «{u.Login}» успешно разблокирована.",
                "Пользователь разблокирован", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem is not User u)
            {
                MessageBox.Show("Выберите пользователя для удаления.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (u == currentUser)
            {
                MessageBox.Show("Нельзя удалить собственную учетную запись.",
                    "Недопустимое действие", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!CanManage(u))
            {
                MessageBox.Show("Недостаточно прав для удаления этого пользователя.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            users.Remove(u);
            RefreshGrid();
            MessageBox.Show($"Пользователь «{u.Login}» удален.",
                "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            currentUser = null;
            AdminPanel.Visibility = Visibility.Collapsed;
            UserPanel.Visibility = Visibility.Collapsed;
            LoginPanel.Visibility = Visibility.Visible;
            txtLogin.Clear();
            txtPass.Clear();
            txtSearch.Clear();
            ShufflePuzzle();
        }
    }
}