using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class ReferencePage : BasePage
    {
        private DataGridView _sportsGrid;
        private DataGridView _disciplinesGrid;
        private DataGridView _organizationsGrid;

        public ReferencePage(Db db) : base(db, "Справочники",
            "Виды спорта, дисциплины и организации — единая нормативно-справочная основа") { }

        public override void ReloadData()
        {
            if (_sportsGrid == null) BuildUi();
            ReloadSports(null);
            ReloadDisciplines(null);
            ReloadOrganizations(null);
        }

        private void BuildUi()
        {
            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = Theme.Font(10F, false);
            tabs.Padding = new Point(18, 8);
            tabs.TabPages.Add(BuildSportsTab());
            tabs.TabPages.Add(BuildDisciplinesTab());
            tabs.TabPages.Add(BuildOrganizationsTab());
            Content.Controls.Add(tabs);
        }

        private TabPage NewTab(string title)
        {
            TabPage page = new TabPage(title);
            page.BackColor = Theme.Bg;
            page.Padding = new Padding(8);
            return page;
        }

        private TabPage BuildSportsTab()
        {
            TabPage page = NewTab("Виды спорта");
            _sportsGrid = Ui.CreateGrid();
            Button add = Ui.PrimaryButton("Добавить");
            Button edit = Ui.ToolButton("Изменить");
            Button delete = Ui.DangerButton("Удалить");
            add.Click += delegate { ShowSportEditor(null); };
            edit.Click += delegate { EditSport(); };
            delete.Click += delegate { DeleteSport(); };
            _sportsGrid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditSport(); };
            page.Controls.Add(Ui.Card("Виды спорта", _sportsGrid, add, edit, delete));
            return page;
        }

        private TabPage BuildDisciplinesTab()
        {
            TabPage page = NewTab("Дисциплины");
            _disciplinesGrid = Ui.CreateGrid();
            Button add = Ui.PrimaryButton("Добавить");
            Button edit = Ui.ToolButton("Изменить");
            Button delete = Ui.DangerButton("Удалить");
            add.Click += delegate { ShowDisciplineEditor(null); };
            edit.Click += delegate { EditDiscipline(); };
            delete.Click += delegate { DeleteDiscipline(); };
            _disciplinesGrid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditDiscipline(); };
            page.Controls.Add(Ui.Card("Дисциплины", _disciplinesGrid, add, edit, delete));
            return page;
        }

        private TabPage BuildOrganizationsTab()
        {
            TabPage page = NewTab("Организации");
            _organizationsGrid = Ui.CreateGrid();
            Button add = Ui.PrimaryButton("Добавить");
            Button edit = Ui.ToolButton("Изменить");
            Button delete = Ui.DangerButton("Удалить");
            add.Click += delegate { ShowOrganizationEditor(null); };
            edit.Click += delegate { EditOrganization(); };
            delete.Click += delegate { DeleteOrganization(); };
            _organizationsGrid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditOrganization(); };
            page.Controls.Add(Ui.Card("Организации", _organizationsGrid, add, edit, delete));
            return page;
        }

        private void ReloadSports(long? selectId)
        {
            DataTable table = Db.Query(
                "SELECT s.sport_id, s.sport_name, s.description, " +
                "(SELECT COUNT(*) FROM disciplines d WHERE d.sport_id=s.sport_id) AS disciplines_count, " +
                "(SELECT COUNT(*) FROM teams t WHERE t.sport_id=s.sport_id) AS teams_count " +
                "FROM sports s ORDER BY s.sport_name");
            Ui.BindGrid(_sportsGrid, table, "sport_id");
            SetHeader(_sportsGrid, "sport_name", "Вид спорта");
            SetHeader(_sportsGrid, "description", "Описание");
            SetHeader(_sportsGrid, "disciplines_count", "Дисциплин");
            SetHeader(_sportsGrid, "teams_count", "Команд");
            if (selectId.HasValue) Ui.SelectRow(_sportsGrid, "sport_id", selectId.Value);
        }

        private void ReloadDisciplines(long? selectId)
        {
            DataTable table = Db.Query(
                "SELECT d.discipline_id, s.sport_name, d.discipline_name, d.result_type, d.result_unit, " +
                "(SELECT COUNT(*) FROM events ev WHERE ev.discipline_id=d.discipline_id) AS events_count " +
                "FROM disciplines d JOIN sports s ON s.sport_id=d.sport_id ORDER BY s.sport_name, d.discipline_name");
            Ui.BindGrid(_disciplinesGrid, table, "discipline_id");
            SetHeader(_disciplinesGrid, "sport_name", "Вид спорта");
            SetHeader(_disciplinesGrid, "discipline_name", "Дисциплина");
            SetHeader(_disciplinesGrid, "result_type", "Тип результата");
            SetHeader(_disciplinesGrid, "result_unit", "Единица");
            SetHeader(_disciplinesGrid, "events_count", "Видов программы");
            if (selectId.HasValue) Ui.SelectRow(_disciplinesGrid, "discipline_id", selectId.Value);
        }

        private void ReloadOrganizations(long? selectId)
        {
            DataTable table = Db.Query(
                "SELECT o.organization_id, o.name, o.short_name, o.org_type, o.city, o.phone, o.email, " +
                "(SELECT COUNT(*) FROM teams t WHERE t.organization_id=o.organization_id) AS teams_count " +
                "FROM organizations o ORDER BY o.name");
            Ui.BindGrid(_organizationsGrid, table, "organization_id");
            SetHeader(_organizationsGrid, "name", "Организация");
            SetHeader(_organizationsGrid, "short_name", "Сокращение");
            SetHeader(_organizationsGrid, "org_type", "Тип");
            SetHeader(_organizationsGrid, "city", "Город");
            SetHeader(_organizationsGrid, "phone", "Телефон");
            SetHeader(_organizationsGrid, "email", "E-mail");
            SetHeader(_organizationsGrid, "teams_count", "Команд");
            if (selectId.HasValue) Ui.SelectRow(_organizationsGrid, "organization_id", selectId.Value);
        }

        private static void SetHeader(DataGridView grid, string column, string text)
        {
            if (grid.Columns[column] != null) grid.Columns[column].HeaderText = text;
        }

        private List<Choice> SportChoices()
        {
            List<Choice> choices = new List<Choice>();
            foreach (DataRow row in Db.Query("SELECT sport_id, sport_name FROM sports ORDER BY sport_name").Rows)
                choices.Add(new Choice(Convert.ToString(row["sport_name"]), row["sport_id"]));
            return choices;
        }

        private List<Choice> OrgChoices()
        {
            List<Choice> choices = new List<Choice>();
            foreach (DataRow row in Db.Query("SELECT organization_id, short_name FROM organizations ORDER BY short_name").Rows)
                choices.Add(new Choice(Convert.ToString(row["short_name"]), row["organization_id"]));
            return choices;
        }

        private void ShowSportEditor(DataRow row)
        {
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Text("sport_name", "Вид спорта", true));
            fields.Add(FieldSpec.Memo("description", "Описание"));
            Dictionary<string, object> initial = row == null ? new Dictionary<string, object>() : EditDialog.RowDictionary(row);
            EditDialog dialog = new EditDialog(row == null ? "Новый вид спорта" : "Редактирование вида спорта",
                String.Empty, fields, initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long id;
                if (row == null)
                    id = Db.Insert("INSERT INTO sports (sport_name, description) VALUES (?, ?)",
                        dialog.Values["sport_name"], dialog.Values["description"]);
                else
                {
                    id = Convert.ToInt64(row["sport_id"]);
                    Db.Execute("UPDATE sports SET sport_name=?, description=? WHERE sport_id=?",
                        dialog.Values["sport_name"], dialog.Values["description"], id);
                }
                ReloadSports(id);
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditSport()
        {
            long? id = Ui.SelectedId(_sportsGrid, "sport_id");
            if (!id.HasValue) return;
            ShowSportEditor(Db.Query("SELECT * FROM sports WHERE sport_id=?", id.Value).Rows[0]);
        }

        private void DeleteSport()
        {
            long? id = Ui.SelectedId(_sportsGrid, "sport_id");
            if (!id.HasValue) return;
            string name = Ui.CellText(_sportsGrid.CurrentRow, "sport_name");
            if (!Ui.Confirm(this, "Удалить вид спорта «" + name + "»?")) return;
            try { Db.Execute("DELETE FROM sports WHERE sport_id=?", id.Value); ReloadSports(null); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Не удалось удалить", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowDisciplineEditor(DataRow row)
        {
            List<Choice> types = new List<Choice>();
            types.Add(new Choice("Время (меньше — лучше)", "TIME"));
            types.Add(new Choice("Количественный результат", "SCORE"));
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Combo("sport_id", "Вид спорта", true, SportChoices()));
            fields.Add(FieldSpec.Text("discipline_name", "Дисциплина", true));
            fields.Add(FieldSpec.Combo("result_type", "Тип результата", true, types));
            fields.Add(FieldSpec.Text("result_unit", "Единица измерения", true));
            Dictionary<string, object> initial = row == null ? new Dictionary<string, object>() : EditDialog.RowDictionary(row);
            if (row == null) initial["result_type"] = "TIME";
            EditDialog dialog = new EditDialog(row == null ? "Новая дисциплина" : "Редактирование дисциплины",
                "Время сравнивается по возрастанию, количественный результат — по убыванию.",
                fields, initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long id;
                if (row == null)
                    id = Db.Insert("INSERT INTO disciplines (sport_id, discipline_name, result_type, result_unit) VALUES (?, ?, ?, ?)",
                        dialog.Values["sport_id"], dialog.Values["discipline_name"], dialog.Values["result_type"], dialog.Values["result_unit"]);
                else
                {
                    id = Convert.ToInt64(row["discipline_id"]);
                    Db.Execute("UPDATE disciplines SET sport_id=?, discipline_name=?, result_type=?, result_unit=? WHERE discipline_id=?",
                        dialog.Values["sport_id"], dialog.Values["discipline_name"], dialog.Values["result_type"],
                        dialog.Values["result_unit"], id);
                }
                ReloadDisciplines(id);
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditDiscipline()
        {
            long? id = Ui.SelectedId(_disciplinesGrid, "discipline_id");
            if (!id.HasValue) return;
            ShowDisciplineEditor(Db.Query("SELECT * FROM disciplines WHERE discipline_id=?", id.Value).Rows[0]);
        }

        private void DeleteDiscipline()
        {
            long? id = Ui.SelectedId(_disciplinesGrid, "discipline_id");
            if (!id.HasValue) return;
            string name = Ui.CellText(_disciplinesGrid.CurrentRow, "discipline_name");
            if (!Ui.Confirm(this, "Удалить дисциплину «" + name + "»?")) return;
            try { Db.Execute("DELETE FROM disciplines WHERE discipline_id=?", id.Value); ReloadDisciplines(null); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Не удалось удалить", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowOrganizationEditor(DataRow row)
        {
            List<Choice> types = new List<Choice>();
            foreach (string t in new string[] { "Клуб", "Спортивная школа", "СШОР", "Академия", "Федерация", "Университетский клуб" })
                types.Add(new Choice(t, t));
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Text("name", "Полное наименование", true));
            fields.Add(FieldSpec.Text("short_name", "Сокращённое наименование", true));
            fields.Add(FieldSpec.Combo("org_type", "Тип", true, types));
            fields.Add(FieldSpec.Text("city", "Город", true));
            fields.Add(FieldSpec.Text("phone", "Телефон", false));
            fields.Add(FieldSpec.Text("email", "E-mail", false));
            Dictionary<string, object> initial = row == null ? new Dictionary<string, object>() : EditDialog.RowDictionary(row);
            if (row == null) { initial["org_type"] = "Клуб"; initial["city"] = "Донецк"; }
            EditDialog dialog = new EditDialog(row == null ? "Новая организация" : "Редактирование организации",
                String.Empty, fields, initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long id;
                if (row == null)
                    id = Db.Insert("INSERT INTO organizations (name, short_name, org_type, city, phone, email) VALUES (?, ?, ?, ?, ?, ?)",
                        dialog.Values["name"], dialog.Values["short_name"], dialog.Values["org_type"], dialog.Values["city"],
                        dialog.Values["phone"], dialog.Values["email"]);
                else
                {
                    id = Convert.ToInt64(row["organization_id"]);
                    Db.Execute("UPDATE organizations SET name=?, short_name=?, org_type=?, city=?, phone=?, email=? WHERE organization_id=?",
                        dialog.Values["name"], dialog.Values["short_name"], dialog.Values["org_type"], dialog.Values["city"],
                        dialog.Values["phone"], dialog.Values["email"], id);
                }
                ReloadOrganizations(id);
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditOrganization()
        {
            long? id = Ui.SelectedId(_organizationsGrid, "organization_id");
            if (!id.HasValue) return;
            ShowOrganizationEditor(Db.Query("SELECT * FROM organizations WHERE organization_id=?", id.Value).Rows[0]);
        }

        private void DeleteOrganization()
        {
            long? id = Ui.SelectedId(_organizationsGrid, "organization_id");
            if (!id.HasValue) return;
            string name = Ui.CellText(_organizationsGrid.CurrentRow, "name");
            if (!Ui.Confirm(this, "Удалить организацию «" + name + "»?")) return;
            try { Db.Execute("DELETE FROM organizations WHERE organization_id=?", id.Value); ReloadOrganizations(null); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Не удалось удалить", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
