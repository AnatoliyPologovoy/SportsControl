using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class ParticipantsPage : BasePage
    {
        private DataGridView _athletesGrid;
        private DataGridView _teamsGrid;
        private DataGridView _coachesGrid;
        private TextBox _athleteSearch;
        private DataTable _athleteSource;

        public ParticipantsPage(Db db) : base(db, "Участники",
            "Спортсмены, команды, составы, тренеры и периоды назначений") { }

        public override void ReloadData()
        {
            if (_athletesGrid == null) BuildUi();
            ReloadAthletes(null);
            ReloadTeams(null);
            ReloadCoaches(null);
        }

        private void BuildUi()
        {
            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = Theme.Font(10F, false);
            tabs.Padding = new Point(18, 8);
            tabs.TabPages.Add(BuildAthletesTab());
            tabs.TabPages.Add(BuildTeamsTab());
            tabs.TabPages.Add(BuildCoachesTab());
            Content.Controls.Add(tabs);
        }

        private TabPage NewTab(string title)
        {
            TabPage p = new TabPage(title);
            p.BackColor = Theme.Bg;
            p.Padding = new Padding(8);
            return p;
        }

        private TabPage BuildAthletesTab()
        {
            TabPage page = NewTab("Спортсмены");
            _athletesGrid = Ui.CreateGrid();
            Button add = Ui.PrimaryButton("Добавить");
            Button edit = Ui.ToolButton("Изменить");
            Button delete = Ui.DangerButton("Удалить");
            add.Click += delegate { ShowAthleteEditor(null); };
            edit.Click += delegate { EditAthlete(); };
            delete.Click += delegate { DeleteAthlete(); };
            _athletesGrid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditAthlete(); };

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Theme.Card;
            FlowLayoutPanel search = Ui.Toolbar();
            Label label = new Label();
            label.Text = "Поиск по фамилии:";
            label.AutoSize = true;
            label.ForeColor = Theme.Muted;
            label.Margin = new Padding(0, 8, 8, 0);
            _athleteSearch = new TextBox();
            _athleteSearch.Width = 230;
            _athleteSearch.Font = Theme.Font(9.5F, false);
            _athleteSearch.Margin = new Padding(0, 4, 8, 0);
            _athleteSearch.TextChanged += delegate { ReloadAthletes(null); };
            Button clear = Ui.ToolButton("Очистить");
            clear.Click += delegate { _athleteSearch.Text = String.Empty; };
            search.Controls.Add(label);
            search.Controls.Add(_athleteSearch);
            search.Controls.Add(clear);
            body.Controls.Add(_athletesGrid);
            body.Controls.Add(search);
            page.Controls.Add(Ui.Card("Спортсмены", body, add, edit, delete));
            return page;
        }

        private TabPage BuildTeamsTab()
        {
            TabPage page = NewTab("Команды");
            _teamsGrid = Ui.CreateGrid();
            Button add = Ui.PrimaryButton("Добавить");
            Button edit = Ui.ToolButton("Изменить");
            Button delete = Ui.DangerButton("Удалить");
            Button roster = Ui.ToolButton("Состав");
            Button coaches = Ui.ToolButton("Тренеры");
            add.Click += delegate { ShowTeamEditor(null); };
            edit.Click += delegate { EditTeam(); };
            delete.Click += delegate { DeleteTeam(); };
            roster.Click += delegate { OpenRoster(); };
            coaches.Click += delegate { OpenTeamCoaches(); };
            _teamsGrid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditTeam(); };
            page.Controls.Add(Ui.Card("Команды", _teamsGrid, add, edit, delete, roster, coaches));
            return page;
        }

        private TabPage BuildCoachesTab()
        {
            TabPage page = NewTab("Тренеры");
            _coachesGrid = Ui.CreateGrid();
            Button add = Ui.PrimaryButton("Добавить");
            Button edit = Ui.ToolButton("Изменить");
            Button delete = Ui.DangerButton("Удалить");
            add.Click += delegate { ShowCoachEditor(null); };
            edit.Click += delegate { EditCoach(); };
            delete.Click += delegate { DeleteCoach(); };
            _coachesGrid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditCoach(); };
            page.Controls.Add(Ui.Card("Тренеры", _coachesGrid, add, edit, delete));
            return page;
        }

        private void ReloadAthletes(long? selectId)
        {
            _athleteSource = Db.Query(
                "SELECT a.*, (SELECT group_concat(t.team_name, '; ') FROM team_members m " +
                "JOIN teams t ON t.team_id=m.team_id WHERE m.athlete_id=a.athlete_id AND m.left_on IS NULL) AS current_team " +
                "FROM athletes a ORDER BY a.last_name, a.first_name");
            DataTable table = new DataTable();
            table.Columns.Add("athlete_id", typeof(long));
            table.Columns.Add("fio");
            table.Columns.Add("gender");
            table.Columns.Add("birth_date");
            table.Columns.Add("age");
            table.Columns.Add("current_team");
            table.Columns.Add("email");
            string query = (_athleteSearch == null ? String.Empty : _athleteSearch.Text.Trim());
            foreach (DataRow row in _athleteSource.Rows)
            {
                string fio = (Convert.ToString(row["last_name"]) + " " + Convert.ToString(row["first_name"]) + " " +
                              Convert.ToString(row["middle_name"])).Trim();
                if (query.Length > 0 && fio.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                table.Rows.Add(row["athlete_id"], fio,
                    Convert.ToString(row["gender"]) == "M" ? "М" : "Ж",
                    InputRules.DateText(row["birth_date"]), InputRules.AgeOn(row["birth_date"], DateTime.Today),
                    InputRules.NullText(row["current_team"]), InputRules.NullText(row["email"]));
            }
            Ui.BindGrid(_athletesGrid, table, "athlete_id");
            SetHeader(_athletesGrid, "fio", "Спортсмен");
            SetHeader(_athletesGrid, "gender", "Пол");
            SetHeader(_athletesGrid, "birth_date", "Дата рождения");
            SetHeader(_athletesGrid, "age", "Возраст");
            SetHeader(_athletesGrid, "current_team", "Текущая команда");
            SetHeader(_athletesGrid, "email", "E-mail");
            _athletesGrid.Columns["fio"].FillWeight = 36;
            _athletesGrid.Columns["gender"].FillWeight = 7;
            _athletesGrid.Columns["birth_date"].FillWeight = 16;
            _athletesGrid.Columns["age"].FillWeight = 8;
            _athletesGrid.Columns["current_team"].FillWeight = 24;
            _athletesGrid.Columns["email"].FillWeight = 18;
            if (selectId.HasValue) Ui.SelectRow(_athletesGrid, "athlete_id", selectId.Value);
        }

        private void ReloadTeams(long? selectId)
        {
            DataTable table = Db.Query(
                "SELECT t.team_id, t.team_name, s.sport_name, o.short_name AS org_short_name, t.gender, t.age_group, " +
                "t.is_active, (SELECT COUNT(*) FROM team_members m WHERE m.team_id=t.team_id AND m.left_on IS NULL) AS members_count " +
                "FROM teams t JOIN sports s ON s.sport_id=t.sport_id JOIN organizations o ON o.organization_id=t.organization_id " +
                "ORDER BY s.sport_name, t.team_name");
            DataTable view = new DataTable();
            view.Columns.Add("team_id", typeof(long));
            view.Columns.Add("team_name"); view.Columns.Add("sport_name"); view.Columns.Add("org_short_name");
            view.Columns.Add("gender"); view.Columns.Add("age_group"); view.Columns.Add("members_count"); view.Columns.Add("active");
            foreach (DataRow row in table.Rows)
                view.Rows.Add(row["team_id"], row["team_name"], row["sport_name"], row["org_short_name"],
                    InputRules.GenderRu(row["gender"]), row["age_group"], row["members_count"],
                    Convert.ToInt32(row["is_active"]) == 0 ? "архив" : "действует");
            Ui.BindGrid(_teamsGrid, view, "team_id");
            SetHeader(_teamsGrid, "team_name", "Команда");
            SetHeader(_teamsGrid, "sport_name", "Вид спорта");
            SetHeader(_teamsGrid, "org_short_name", "Организация");
            SetHeader(_teamsGrid, "gender", "Категория");
            SetHeader(_teamsGrid, "age_group", "Возраст");
            SetHeader(_teamsGrid, "members_count", "Состав");
            SetHeader(_teamsGrid, "active", "Статус");
            _teamsGrid.Columns["team_name"].FillWeight = 32;
            _teamsGrid.Columns["sport_name"].FillWeight = 21;
            _teamsGrid.Columns["org_short_name"].FillWeight = 18;
            _teamsGrid.Columns["gender"].FillWeight = 14;
            _teamsGrid.Columns["age_group"].FillWeight = 8;
            _teamsGrid.Columns["members_count"].FillWeight = 8;
            _teamsGrid.Columns["active"].FillWeight = 10;
            if (selectId.HasValue) Ui.SelectRow(_teamsGrid, "team_id", selectId.Value);
        }

        private void ReloadCoaches(long? selectId)
        {
            DataTable table = Db.Query(
                "SELECT c.coach_id, c.last_name, c.first_name, c.middle_name, c.qualification, c.phone, c.email, " +
                "(SELECT COUNT(DISTINCT tc.team_id) FROM team_coaches tc WHERE tc.coach_id=c.coach_id) AS teams_count " +
                "FROM coaches c ORDER BY c.last_name, c.first_name");
            DataTable view = new DataTable();
            view.Columns.Add("coach_id", typeof(long)); view.Columns.Add("fio"); view.Columns.Add("qualification");
            view.Columns.Add("phone"); view.Columns.Add("email"); view.Columns.Add("teams_count");
            foreach (DataRow row in table.Rows)
                view.Rows.Add(row["coach_id"],
                    (Convert.ToString(row["last_name"]) + " " + Convert.ToString(row["first_name"]) + " " +
                     Convert.ToString(row["middle_name"])).Trim(),
                    row["qualification"], InputRules.NullText(row["phone"]), InputRules.NullText(row["email"]), row["teams_count"]);
            Ui.BindGrid(_coachesGrid, view, "coach_id");
            SetHeader(_coachesGrid, "fio", "Тренер");
            SetHeader(_coachesGrid, "qualification", "Квалификация");
            SetHeader(_coachesGrid, "phone", "Телефон");
            SetHeader(_coachesGrid, "email", "E-mail");
            SetHeader(_coachesGrid, "teams_count", "Команд");
            _coachesGrid.Columns["fio"].FillWeight = 40;
            _coachesGrid.Columns["qualification"].FillWeight = 22;
            _coachesGrid.Columns["phone"].FillWeight = 15;
            _coachesGrid.Columns["email"].FillWeight = 17;
            _coachesGrid.Columns["teams_count"].FillWeight = 8;
            if (selectId.HasValue) Ui.SelectRow(_coachesGrid, "coach_id", selectId.Value);
        }

        private static void SetHeader(DataGridView grid, string column, string text)
        {
            if (grid.Columns[column] != null) grid.Columns[column].HeaderText = text;
        }

        private List<Choice> GenderChoices()
        {
            List<Choice> list = new List<Choice>();
            list.Add(new Choice("Мужской", "M")); list.Add(new Choice("Женский", "F"));
            return list;
        }

        private List<Choice> TeamGenderChoices()
        {
            List<Choice> list = new List<Choice>();
            list.Add(new Choice("Мужчины", "M")); list.Add(new Choice("Женщины", "F")); list.Add(new Choice("Смешанная", "MIX"));
            return list;
        }

        private List<Choice> OrgChoices()
        {
            List<Choice> list = new List<Choice>();
            foreach (DataRow row in Db.Query("SELECT organization_id, short_name FROM organizations ORDER BY short_name").Rows)
                list.Add(new Choice(Convert.ToString(row["short_name"]), row["organization_id"]));
            return list;
        }

        private List<Choice> SportChoices()
        {
            List<Choice> list = new List<Choice>();
            foreach (DataRow row in Db.Query("SELECT sport_id, sport_name FROM sports ORDER BY sport_name").Rows)
                list.Add(new Choice(Convert.ToString(row["sport_name"]), row["sport_id"]));
            return list;
        }

        private void ShowAthleteEditor(DataRow row)
        {
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Text("last_name", "Фамилия", true));
            fields.Add(FieldSpec.Text("first_name", "Имя", true));
            fields.Add(FieldSpec.Text("middle_name", "Отчество", false));
            fields.Add(FieldSpec.Combo("gender", "Пол", true, GenderChoices()));
            fields.Add(FieldSpec.Date("birth_date", "Дата рождения", true));
            fields.Add(FieldSpec.Text("email", "E-mail", false));
            fields.Add(FieldSpec.Text("phone", "Телефон", false));
            Dictionary<string, object> initial = row == null ? new Dictionary<string, object>() : EditDialog.RowDictionary(row);
            if (row == null) initial["gender"] = "M";
            EditDialog dialog = new EditDialog(row == null ? "Новый спортсмен" : "Редактирование спортсмена",
                String.Empty, fields, initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long id;
                if (row == null)
                    id = Db.Insert("INSERT INTO athletes (last_name, first_name, middle_name, gender, birth_date, email, phone) VALUES (?, ?, ?, ?, ?, ?, ?)",
                        dialog.Values["last_name"], dialog.Values["first_name"], dialog.Values["middle_name"],
                        dialog.Values["gender"], dialog.Values["birth_date"], dialog.Values["email"], dialog.Values["phone"]);
                else
                {
                    id = Convert.ToInt64(row["athlete_id"]);
                    Db.Execute("UPDATE athletes SET last_name=?, first_name=?, middle_name=?, gender=?, birth_date=?, email=?, phone=? WHERE athlete_id=?",
                        dialog.Values["last_name"], dialog.Values["first_name"], dialog.Values["middle_name"],
                        dialog.Values["gender"], dialog.Values["birth_date"], dialog.Values["email"], dialog.Values["phone"], id);
                }
                ReloadAthletes(id);
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditAthlete()
        {
            long? id = Ui.SelectedId(_athletesGrid, "athlete_id");
            if (!id.HasValue) return;
            ShowAthleteEditor(Db.Query("SELECT * FROM athletes WHERE athlete_id=?", id.Value).Rows[0]);
        }

        private void DeleteAthlete()
        {
            long? id = Ui.SelectedId(_athletesGrid, "athlete_id");
            if (!id.HasValue) return;
            string name = InputRules.NullText(_athletesGrid.CurrentRow.Cells["fio"].Value);
            if (!Ui.Confirm(this, "Удалить спортсмена " + name + "?\n\nЕсли он входил в состав или участвовал в соревнованиях, удаление будет запрещено.")) return;
            try { Db.Execute("DELETE FROM athletes WHERE athlete_id=?", id.Value); ReloadAthletes(null); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Не удалось удалить", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowTeamEditor(DataRow row)
        {
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Combo("organization_id", "Организация", true, OrgChoices()));
            fields.Add(FieldSpec.Combo("sport_id", "Вид спорта", true, SportChoices()));
            fields.Add(FieldSpec.Text("team_name", "Название команды", true));
            fields.Add(FieldSpec.Combo("gender", "Категория", true, TeamGenderChoices()));
            fields.Add(FieldSpec.Text("age_group", "Возрастная группа", true));
            fields.Add(FieldSpec.Check("is_active", "Действующая команда"));
            Dictionary<string, object> initial = row == null ? new Dictionary<string, object>() : EditDialog.RowDictionary(row);
            if (row == null) { initial["gender"] = "MIX"; initial["is_active"] = 1; initial["age_group"] = "18+"; }
            EditDialog dialog = new EditDialog(row == null ? "Новая команда" : "Редактирование команды",
                "Команда относится к одному виду спорта и одной организации.", fields, initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long id;
                if (row == null)
                    id = Db.Insert("INSERT INTO teams (organization_id, sport_id, team_name, gender, age_group, is_active) VALUES (?, ?, ?, ?, ?, ?)",
                        dialog.Values["organization_id"], dialog.Values["sport_id"], dialog.Values["team_name"],
                        dialog.Values["gender"], dialog.Values["age_group"], dialog.Values["is_active"]);
                else
                {
                    id = Convert.ToInt64(row["team_id"]);
                    Db.Execute("UPDATE teams SET organization_id=?, sport_id=?, team_name=?, gender=?, age_group=?, is_active=? WHERE team_id=?",
                        dialog.Values["organization_id"], dialog.Values["sport_id"], dialog.Values["team_name"],
                        dialog.Values["gender"], dialog.Values["age_group"], dialog.Values["is_active"], id);
                }
                ReloadTeams(id);
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditTeam()
        {
            long? id = Ui.SelectedId(_teamsGrid, "team_id");
            if (!id.HasValue) return;
            ShowTeamEditor(Db.Query("SELECT * FROM teams WHERE team_id=?", id.Value).Rows[0]);
        }

        private void DeleteTeam()
        {
            long? id = Ui.SelectedId(_teamsGrid, "team_id");
            if (!id.HasValue) return;
            string name = InputRules.NullText(_teamsGrid.CurrentRow.Cells["team_name"].Value);
            if (!Ui.Confirm(this, "Удалить команду «" + name + "»?\n\nБудут удалены её состав и тренерские назначения; при наличии заявок удаление будет запрещено.")) return;
            try { Db.Execute("DELETE FROM teams WHERE team_id=?", id.Value); ReloadTeams(null); ReloadCoaches(null); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Не удалось удалить", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowCoachEditor(DataRow row)
        {
            List<Choice> degrees = new List<Choice>();
            foreach (string x in new string[] { "Высшая категория", "Первая категория", "Вторая категория", "Без категории" })
                degrees.Add(new Choice(x, x));
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Text("last_name", "Фамилия", true));
            fields.Add(FieldSpec.Text("first_name", "Имя", true));
            fields.Add(FieldSpec.Text("middle_name", "Отчество", false));
            fields.Add(FieldSpec.Text("phone", "Телефон", false));
            fields.Add(FieldSpec.Text("email", "E-mail", false));
            fields.Add(FieldSpec.Combo("qualification", "Квалификация", true, degrees));
            Dictionary<string, object> initial = row == null ? new Dictionary<string, object>() : EditDialog.RowDictionary(row);
            if (row == null) initial["qualification"] = "Без категории";
            EditDialog dialog = new EditDialog(row == null ? "Новый тренер" : "Редактирование тренера", String.Empty, fields, initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long id;
                if (row == null)
                    id = Db.Insert("INSERT INTO coaches (last_name, first_name, middle_name, phone, email, qualification) VALUES (?, ?, ?, ?, ?, ?)",
                        dialog.Values["last_name"], dialog.Values["first_name"], dialog.Values["middle_name"],
                        dialog.Values["phone"], dialog.Values["email"], dialog.Values["qualification"]);
                else
                {
                    id = Convert.ToInt64(row["coach_id"]);
                    Db.Execute("UPDATE coaches SET last_name=?, first_name=?, middle_name=?, phone=?, email=?, qualification=? WHERE coach_id=?",
                        dialog.Values["last_name"], dialog.Values["first_name"], dialog.Values["middle_name"],
                        dialog.Values["phone"], dialog.Values["email"], dialog.Values["qualification"], id);
                }
                ReloadCoaches(id);
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditCoach()
        {
            long? id = Ui.SelectedId(_coachesGrid, "coach_id");
            if (!id.HasValue) return;
            ShowCoachEditor(Db.Query("SELECT * FROM coaches WHERE coach_id=?", id.Value).Rows[0]);
        }

        private void DeleteCoach()
        {
            long? id = Ui.SelectedId(_coachesGrid, "coach_id");
            if (!id.HasValue) return;
            string name = Ui.CellText(_coachesGrid.CurrentRow, "fio");
            if (!Ui.Confirm(this, "Удалить тренера " + name + "?\n\nЕсли у него есть назначения в командах, удаление будет запрещено.")) return;
            try { Db.Execute("DELETE FROM coaches WHERE coach_id=?", id.Value); ReloadCoaches(null); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Не удалось удалить", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OpenRoster()
        {
            long? id = Ui.SelectedId(_teamsGrid, "team_id");
            if (!id.HasValue) return;
            string name = Ui.CellText(_teamsGrid.CurrentRow, "team_name");
            using (RosterDialog dialog = new RosterDialog(Db, id.Value, name))
            {
                dialog.ShowDialog(this);
            }
            ReloadTeams(id);
        }

        private void OpenTeamCoaches()
        {
            long? id = Ui.SelectedId(_teamsGrid, "team_id");
            if (!id.HasValue) return;
            string name = Ui.CellText(_teamsGrid.CurrentRow, "team_name");
            using (TeamCoachesDialog dialog = new TeamCoachesDialog(Db, id.Value, name))
            {
                dialog.ShowDialog(this);
            }
            ReloadTeams(id);
            ReloadCoaches(null);
        }
    }
}
