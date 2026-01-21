using System;
using System.Data;
using System.Data.SQLite;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Alpine_club
{
    public partial class Form1 : Form
    {
        private static readonly string ConnectionString = "Data Source=Alpineclub.db;Version=3;";
        private string currentTable = "Climbers";

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Проверяем наличие файла базы данных
            if (!File.Exists("Alpineclub.db"))
            {
                MessageBox.Show("Файл базы данных 'Alpineclub.db' не найден в папке с программой!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // Можно добавить закрытие формы, если база обязательна
                // this.Close();
                return; // Выходим из загрузки, не пытаясь загрузить данные
            }

            // Загружаем ComboBox'ы с данными при запуске
            LoadComboBoxes();

            // Если база существует, загружаем данные
            tabControl1_SelectedIndexChanged(null, EventArgs.Empty);
        }

        private void LoadComboBoxes()
        {
            // Загрузка групп в comboBoxAscentGroup
            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    var dtGroups = new DataTable();
                    using (var cmd = new SQLiteCommand("SELECT ID_group FROM Groups ORDER BY ID_group ASC", conn))
                    using (var adapter = new SQLiteDataAdapter(cmd))
                    {
                        adapter.Fill(dtGroups);
                    }
                    comboBoxAscentGroup.DataSource = dtGroups;
                    comboBoxAscentGroup.DisplayMember = "ID_group";
                    comboBoxAscentGroup.ValueMember = "ID_group";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки групп: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // Загрузка гор в comboBoxAscentMountain
            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    var dtMountains = new DataTable();
                    using (var cmd = new SQLiteCommand("SELECT ID_mount, name FROM Mountains ORDER BY name ASC", conn))
                    using (var adapter = new SQLiteDataAdapter(cmd))
                    {
                        adapter.Fill(dtMountains);
                    }
                    comboBoxAscentMountain.DataSource = dtMountains;
                    comboBoxAscentMountain.DisplayMember = "name";
                    comboBoxAscentMountain.ValueMember = "ID_mount";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки гор: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // === ЗАГРУЗКА ДАННЫХ ===

        private void LoadClimbers()
        {
            dgw.DataSource = SelectData("SELECT ID_climber AS ID, name AS Имя, surname AS Фамилия, gender AS Пол, age AS Возраст, qualification AS Квалификация FROM Climbers");
            label1.Text = "Таблица Альпинистов";
            currentTable = "Climbers";
        }

        private void LoadMountains()
        {
            dgw.DataSource = SelectData("SELECT ID_mount AS ID, name AS Название, height AS Высота, country AS Страна, difficulty AS Сложность FROM Mountains");
            label1.Text = "Таблица Гор";
            currentTable = "Mountains";
        }

        private void LoadAscents()
        {
            string query = @"
                SELECT
                    a.ID_ascent AS ID,
                    m.name AS Гора,
                    g.ID_group AS Группа,
                    c.name || ' ' || c.surname AS Руководитель,
                    a.date_start AS 'Дата начала',
                    a.date_end AS 'Дата окончания',
                    CASE a.successful WHEN 1 THEN 'Успешно' ELSE 'Неудача' END AS Результат,
                    m.difficulty AS Сложность
                FROM Ascents a
                JOIN Mountains m ON a.ID_mount = m.ID_mount
                JOIN Groups g ON a.ID_group = g.ID_group
                JOIN Climbers c ON g.ID_leader = c.ID_climber
                ORDER BY a.date_start DESC";
            dgw.DataSource = SelectData(query);
            label1.Text = "Восхождения";
            currentTable = "Ascents";
        }

        private void LoadGroups()
        {
            string query = @"
                SELECT
                    g.ID_group AS ID,
                    c.name || ' ' || c.surname AS Руководитель
                FROM Groups g
                JOIN Climbers c ON g.ID_leader = c.ID_climber";
            dgw.DataSource = SelectData(query);
            label1.Text = "Группы";
            currentTable = "Groups";
        }

        // === ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ===

        private DataTable SelectData(string query)
        {
            var dt = new DataTable();
            using (var conn = new SQLiteConnection(ConnectionString))
            using (var cmd = new SQLiteCommand(query, conn))
            using (var adapter = new SQLiteDataAdapter(cmd))
            {
                conn.Open();
                adapter.Fill(dt);
            }
            return dt;
        }

        private void ExecuteNonQuery(string query)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            using (var cmd = new SQLiteCommand(query, conn))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // === АВТОЗАГРУЗКА ПРИ ПЕРЕКЛЮЧЕНИИ ВКЛАДОК ===

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            switch (tabControl1.SelectedIndex)
            {
                case 0:
                    LoadClimbers();
                    break;
                case 1:
                    LoadMountains();
                    break;
                case 2:
                    LoadAscents();
                    break;
                case 3:
                    LoadGroups();
                    break;
            }
        }

        // === ДОБАВЛЕНИЕ ===

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            try
            {
                if (currentTable == "Climbers")
                {
                    string name = textBox1.Text.Trim();
                    string surname = textBox2.Text.Trim();
                    string gender = comboBoxGender.SelectedItem?.ToString() ?? "";
                    if (string.IsNullOrEmpty(gender))
                    {
                        MessageBox.Show("Выберите пол.");
                        return;
                    }
                    if (!int.TryParse(textBoxAge.Text.Trim(), out int age) || age <= 0 || age > 120)
                    {
                        MessageBox.Show("Возраст должен быть целым числом от 1 до 120.");
                        return;
                    }
                    string qualification = comboBoxQualification.SelectedItem?.ToString() ?? "";
                    if (string.IsNullOrEmpty(qualification))
                    {
                        MessageBox.Show("Выберите квалификацию.");
                        return;
                    }

                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(surname))
                    {
                        MessageBox.Show("Заполните все обязательные поля.");
                        return;
                    }

                    using (var conn = new SQLiteConnection(ConnectionString))
                    {
                        conn.Open();
                        using (var cmd = new SQLiteCommand("INSERT INTO Climbers (name, surname, gender, age, qualification) VALUES (@n, @s, @g, @a, @q)", conn))
                        {
                            cmd.Parameters.AddWithValue("@n", name);
                            cmd.Parameters.AddWithValue("@s", surname);
                            cmd.Parameters.AddWithValue("@g", gender);
                            cmd.Parameters.AddWithValue("@a", age);
                            cmd.Parameters.AddWithValue("@q", qualification);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Альпинист добавлен!");
                    LoadClimbers();
                }
                else if (currentTable == "Mountains")
                {
                    string name = textBox4.Text.Trim();
                    string country = textBox5.Text.Trim();
                    if (!int.TryParse(textBoxHeight.Text.Trim(), out int height) || height <= 0)
                    {
                        MessageBox.Show("Высота должна быть целым числом > 0");
                        return;
                    }
                    string difficulty = comboBoxDifficulty.SelectedItem?.ToString() ?? "";
                    if (string.IsNullOrEmpty(difficulty))
                    {
                        MessageBox.Show("Выберите сложность маршрута.");
                        return;
                    }

                    using (var conn = new SQLiteConnection(ConnectionString))
                    {
                        conn.Open();
                        using (var cmd = new SQLiteCommand("INSERT INTO Mountains (name, height, country, difficulty) VALUES (@n, @h, @c, @d)", conn))
                        {
                            cmd.Parameters.AddWithValue("@n", name);
                            cmd.Parameters.AddWithValue("@h", height);
                            cmd.Parameters.AddWithValue("@c", country);
                            cmd.Parameters.AddWithValue("@d", difficulty);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Гора добавлена!");
                    LoadMountains();
                }
                else
                {
                    MessageBox.Show("Добавление записей доступно только для Альпинистов и Гор.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        // === ДОБАВЛЕНИЕ ГРУПП ===

        private void buttonAddGroup_Click(object sender, EventArgs e)
        {
            try
            {
                int leaderId = (int)numericUpDownLeaderId.Value;

                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Climbers WHERE ID_climber = @lid", conn))
                    {
                        cmd.Parameters.AddWithValue("@lid", leaderId);
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        if (count == 0)
                        {
                            MessageBox.Show("Альпинист с указанным ID не найден.");
                            return;
                        }
                    }

                    using (var insertCmd = new SQLiteCommand("INSERT INTO Groups (ID_leader) VALUES (@lid)", conn))
                    {
                        insertCmd.Parameters.AddWithValue("@lid", leaderId);
                        insertCmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Группа добавлена!");

                // Перезагружаем ComboBox'ы и таблицу
                LoadComboBoxes();
                LoadGroups();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления группы: {ex.Message}");
            }
        }

        // === ДОБАВЛЕНИЕ УЧАСТНИКА В ГРУППУ ===

        private void buttonAddClimberToGroup_Click(object sender, EventArgs e)
        {
            try
            {
                int groupId = (int)numericUpDownGroupId.Value;
                int climberId = (int)numericUpDownClimberId.Value;

                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();

                    // Проверим, существует ли такая группа
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Groups WHERE ID_group = @gid", conn))
                    {
                        cmd.Parameters.AddWithValue("@gid", groupId);
                        int groupCount = Convert.ToInt32(cmd.ExecuteScalar());
                        if (groupCount == 0)
                        {
                            MessageBox.Show("Группа с указанным ID не найдена.");
                            return;
                        }
                    }

                    // Проверим, существует ли альпинист
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Climbers WHERE ID_climber = @cid", conn))
                    {
                        cmd.Parameters.AddWithValue("@cid", climberId);
                        int climberCount = Convert.ToInt32(cmd.ExecuteScalar());
                        if (climberCount == 0)
                        {
                            MessageBox.Show("Альпинист с указанным ID не найден.");
                            return;
                        }
                    }

                    // Проверим, не является ли он уже участником этой группы
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Group_Climber WHERE ID_group = @gid AND ID_climber = @cid", conn))
                    {
                        cmd.Parameters.AddWithValue("@gid", groupId);
                        cmd.Parameters.AddWithValue("@cid", climberId);
                        int existingCount = Convert.ToInt32(cmd.ExecuteScalar());
                        if (existingCount > 0)
                        {
                            MessageBox.Show("Альпинист уже состоит в этой группе.");
                            return;
                        }
                    }

                    // Добавляем альпиниста в группу
                    using (var cmd = new SQLiteCommand("INSERT INTO Group_Climber (ID_group, ID_climber) VALUES (@gid, @cid)", conn))
                    {
                        cmd.Parameters.AddWithValue("@gid", groupId);
                        cmd.Parameters.AddWithValue("@cid", climberId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Альпинист добавлен в группу!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления участника в группу: {ex.Message}");
            }
        }

        // === ДОБАВЛЕНИЕ ВОСХОЖДЕНИЯ ===

        private void buttonAddAscent_Click(object sender, EventArgs e)
        {
            try
            {
                // Получаем выбранные ID из ComboBox
                if (!int.TryParse(comboBoxAscentGroup.SelectedValue?.ToString(), out int groupId))
                {
                    MessageBox.Show("Выберите группу.");
                    return;
                }
                if (!int.TryParse(comboBoxAscentMountain.SelectedValue?.ToString(), out int mountId))
                {
                    MessageBox.Show("Выберите гору.");
                    return;
                }

                DateTime startDate;
                DateTime? endDate = null; // Используем nullable DateTime
                bool isSuccessful = checkBoxAscentSuccessful.Checked;

                // Проверяем формат даты начала
                if (!DateTime.TryParse(textBoxAscentDateStart.Text.Trim(), out startDate))
                {
                    MessageBox.Show("Неверный формат даты начала (ГГГГ-ММ-ДД).");
                    return;
                }

                // Проверяем формат даты окончания (если введена)
                if (!string.IsNullOrEmpty(textBoxAscentDateEnd.Text.Trim()))
                {
                    if (!DateTime.TryParse(textBoxAscentDateEnd.Text.Trim(), out DateTime parsedEndDate))
                    {
                        MessageBox.Show("Неверный формат даты окончания (ГГГГ-ММ-ДД).");
                        return;
                    }
                    endDate = parsedEndDate; // Присваиваем значение
                }
                // Если текстовое поле пустое, endDate останется null

                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();

                    // Проверим, существует ли группа
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Groups WHERE ID_group = @gid", conn))
                    {
                        cmd.Parameters.AddWithValue("@gid", groupId);
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            MessageBox.Show("Выбранная группа не существует.");
                            return;
                        }
                    }

                    // Проверим, существует ли гора
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Mountains WHERE ID_mount = @mid", conn))
                    {
                        cmd.Parameters.AddWithValue("@mid", mountId);
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            MessageBox.Show("Выбранная гора не существует.");
                            return;
                        }
                    }

                    // Вставляем восхождение
                    using (var cmd = new SQLiteCommand(@"
                INSERT INTO Ascents (ID_group, ID_mount, date_start, date_end, successful) 
                VALUES (@gid, @mid, @start, @end, @success)", conn))
                    {
                        cmd.Parameters.AddWithValue("@gid", groupId);
                        cmd.Parameters.AddWithValue("@mid", mountId);
                        cmd.Parameters.AddWithValue("@start", startDate.ToString("yyyy-MM-dd"));
                        // Используем endDate.Value.ToString() если endDate.HasValue, иначе DBNull.Value
                        cmd.Parameters.AddWithValue("@end", endDate.HasValue ? endDate.Value.ToString("yyyy-MM-dd") : (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@success", isSuccessful ? 1 : 0);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Восхождение добавлено!");
                LoadAscents(); // Перезагружаем таблицу восхождений
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления восхождения: {ex.Message}");
            }
        }


        // === УДАЛЕНИЕ ===

        private void button5_Click(object sender, EventArgs e)
        {
            try
            {
                int id = (int)del_id1.Value;
                ExecuteNonQuery($"DELETE FROM Climbers WHERE ID_climber = {id}");
                MessageBox.Show("Альпинист удалён");
                LoadClimbers();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}");
            }
        }

        private void button7_Click(object sender, EventArgs e)
        {
            try
            {
                int id = (int)del_id2.Value;
                ExecuteNonQuery($"DELETE FROM Mountains WHERE ID_mount = {id}");
                MessageBox.Show("Гора удалена");
                LoadMountains();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}");
            }
        }

        private void button8_Click(object sender, EventArgs e)
        {
            try
            {
                int id = (int)numericUpDown1.Value;
                ExecuteNonQuery($"DELETE FROM Ascents WHERE ID_ascent = {id}");
                MessageBox.Show("Восхождение удалено");
                LoadAscents();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}");
            }
        }

        // === ПОИСК ===

        private void buttonSearch_Click(object sender, EventArgs e)
        {
            var conditions = new StringBuilder();
            var cmd = new SQLiteCommand();

            if (!string.IsNullOrWhiteSpace(textBoxEquipmentType.Text))
            {
                if (conditions.Length > 0) conditions.Append(" AND ");
                conditions.Append(" m.name LIKE @mountain ");
                cmd.Parameters.AddWithValue("@mountain", "%" + textBoxEquipmentType.Text + "%");
            }

            // Поиск по дате начала
            if (!string.IsNullOrWhiteSpace(textBoxStartDate.Text))
            {
                if (DateTime.TryParse(textBoxStartDate.Text, out _))
                {
                    if (conditions.Length > 0) conditions.Append(" AND ");
                    conditions.Append(" a.date_start >= @start_date ");
                    cmd.Parameters.AddWithValue("@start_date", textBoxStartDate.Text);
                }
                else
                {
                    MessageBox.Show("Неверный формат даты начала (ГГГГ-ММ-ДД)");
                    return;
                }
            }

            // Поиск по дате окончания
            if (!string.IsNullOrWhiteSpace(textBoxEndDate.Text))
            {
                if (DateTime.TryParse(textBoxEndDate.Text, out _))
                {
                    if (conditions.Length > 0) conditions.Append(" AND ");
                    conditions.Append(" a.date_end <= @end_date ");
                    cmd.Parameters.AddWithValue("@end_date", textBoxEndDate.Text);
                }
                else
                {
                    MessageBox.Show("Неверный формат даты окончания (ГГГГ-ММ-ДД)");
                    return;
                }
            }

            string query = @"
                SELECT
                    a.ID_ascent AS ID,
                    m.name AS Гора,
                    g.ID_group AS Группа,
                    a.date_start AS 'Дата начала',
                    a.date_end AS 'Дата окончания',
                    CASE a.successful WHEN 1 THEN 'Успешно' ELSE 'Неудача' END AS Результат,
                    m.difficulty AS Сложность
                FROM Ascents a
                JOIN Mountains m ON a.ID_mount = m.ID_mount
                JOIN Groups g ON a.ID_group = g.ID_group";

            if (conditions.Length > 0)
                query += " WHERE " + conditions.ToString();

            query += " ORDER BY a.date_start DESC";

            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    cmd.Connection = conn;
                    cmd.CommandText = query;
                    var dt = new DataTable();
                    using (var adapter = new SQLiteDataAdapter(cmd))
                        adapter.Fill(dt);
                    dgw.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска: {ex.Message}");
            }
        }

        // === ДОПОЛНИТЕЛЬНЫЕ ЗАПРОСЫ ПО ТЗ ===

        private void buttonShowAscentsByMountain_Click(object sender, EventArgs e)
        {
            string mountainName = textBoxMountainName.Text.Trim();
            if (string.IsNullOrEmpty(mountainName))
            {
                MessageBox.Show("Введите название горы.");
                return;
            }

            string query = @"
                SELECT
                    a.ID_ascent AS ID,
                    m.name AS Гора,
                    g.ID_group AS Группа,
                    c.name || ' ' || c.surname AS Руководитель,
                    a.date_start AS 'Дата начала',
                    a.date_end AS 'Дата окончания',
                    CASE a.successful WHEN 1 THEN 'Успешно' ELSE 'Неудача' END AS Результат,
                    m.difficulty AS Сложность
                FROM Ascents a
                JOIN Mountains m ON a.ID_mount = m.ID_mount
                JOIN Groups g ON a.ID_group = g.ID_group
                JOIN Climbers c ON g.ID_leader = c.ID_climber
                WHERE m.name LIKE @mountain
                ORDER BY a.date_start DESC";

            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@mountain", "%" + mountainName + "%");
                        var dt = new DataTable();
                        using (var adapter = new SQLiteDataAdapter(cmd))
                            adapter.Fill(dt);
                        dgw.DataSource = dt;
                        label1.Text = $"Восхождения на '{mountainName}'";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void buttonShowAscentsByPerson_Click(object sender, EventArgs e)
        {
            string personName = textBoxPersonName.Text.Trim();
            if (string.IsNullOrEmpty(personName))
            {
                MessageBox.Show("Введите имя или фамилию альпиниста.");
                return;
            }

            string query = @"
                SELECT DISTINCT
                    a.ID_ascent AS ID,
                    m.name AS Гора,
                    g.ID_group AS Группа,
                    l.name || ' ' || l.surname AS Руководитель, -- Имя руководителя
                    a.date_start AS 'Дата начала',
                    a.date_end AS 'Дата окончания',
                    CASE a.successful WHEN 1 THEN 'Успешно' ELSE 'Неудача' END AS Результат,
                    m.difficulty AS Сложность
                FROM Ascents a
                JOIN Mountains m ON a.ID_mount = m.ID_mount
                JOIN Groups g ON a.ID_group = g.ID_group
                JOIN Climbers l ON g.ID_leader = l.ID_climber -- Присоединяем руководителя
                JOIN Group_Climber gc ON a.ID_group = gc.ID_group -- Присоединяем участников группы
                JOIN Climbers c ON gc.ID_climber = c.ID_climber -- Присоединяем конкретного участника
                WHERE c.name || ' ' || c.surname LIKE @person -- Ищем по имени/фамилии участника, а не руководителя
                ORDER BY a.date_start DESC";

            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@person", "%" + personName + "%");
                        var dt = new DataTable();
                        using (var adapter = new SQLiteDataAdapter(cmd))
                            adapter.Fill(dt);
                        dgw.DataSource = dt;
                        label1.Text = $"Восхождения альпиниста '{personName}' (как участника)";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void buttonShowClimbersOnAscent_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(textBoxAscentId.Text.Trim(), out int ascentId))
            {
                MessageBox.Show("Введите корректный ID восхождения.");
                return;
            }

            string query = @"
                SELECT 
                    cl.ID_climber AS ID,
                    cl.name AS Имя,
                    cl.surname AS Фамилия,
                    cl.gender AS Пол,
                    cl.age AS Возраст,
                    cl.qualification AS Квалификация
                FROM Group_Climber gc
                JOIN Climbers cl ON gc.ID_climber = cl.ID_climber
                JOIN Ascents a ON gc.ID_group = a.ID_group
                WHERE a.ID_ascent = @ascent_id";

            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ascent_id", ascentId);
                        var dt = new DataTable();
                        using (var adapter = new SQLiteDataAdapter(cmd))
                            adapter.Fill(dt);
                        dgw.DataSource = dt;
                        label1.Text = $"Альпинисты на восхождении #{ascentId}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void buttonShowClimbersAboveHeight_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(textBoxHeightThreshold.Text.Trim(), out int height))
            {
                MessageBox.Show("Введите корректное значение высоты.");
                return;
            }

            string query = @"
                SELECT DISTINCT
                    cl.ID_climber AS ID,
                    cl.name AS Имя,
                    cl.surname AS Фамилия,
                    cl.gender AS Пол,
                    cl.age AS Возраст,
                    cl.qualification AS Квалификация
                FROM Group_Climber gc
                JOIN Climbers cl ON gc.ID_climber = cl.ID_climber
                JOIN Ascents a ON gc.ID_group = a.ID_group
                JOIN Mountains m ON a.ID_mount = m.ID_mount
                WHERE m.height > @height";

            try
            {
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@height", height);
                        var dt = new DataTable();
                        using (var adapter = new SQLiteDataAdapter(cmd))
                            adapter.Fill(dt);
                        dgw.DataSource = dt;
                        label1.Text = $"Альпинисты, покорившие вершины выше {height} м";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void numericUpDown1_ValueChanged(object sender, EventArgs e) { }
    }
}