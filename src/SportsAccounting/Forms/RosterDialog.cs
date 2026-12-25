using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class RosterDialog : Form
    {
        private readonly Db _db;
        private readonly long _teamId;
        private readonly string _teamName;
        private DataGridView _grid;

        public RosterDialog(Db db, long teamId, string teamName)
        {
            _db = db;
            _teamId = teamId;
            _teamName = teamName;
            Text = "Состав команды";
            Font = Theme.Font(9.5F, false);
            BackColor = Theme.Bg;
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(1040, 560);
            ClientSize = new Size(1200, 660);
            ShowInTaskbar = false;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(Ui.DialogHeader("Состав команды", teamName + " · периоды членства спортсменов"), 0, 0);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(16, 12, 16, 14);
            TableLayoutPanel content = new TableLayoutPanel();
            content.Dock = DockStyle.Fill;
            content.ColumnCount = 1;
            content.RowCount = 2;
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            Button add = Ui.PrimaryButton("Добавить");
            Button edit = Ui.ToolButton("Изменить");
            Button delete = Ui.DangerButton("Удалить");
            Button close = Ui.SecondaryButton("Закрыть");
            add.Click += delegate { AddMember(); };
            edit.Click += delegate { EditMember(); };
            delete.Click += delegate { DeleteMember(); };
            close.Click += delegate { Close(); };
            FlowLayoutPanel tools = Ui.Toolbar(add, edit, delete, close);
            content.Controls.Add(tools, 0, 0);
            _grid = Ui.CreateGrid();
            content.Controls.Add(_grid, 0, 1);
            body.Controls.Add(content);
            root.Controls.Add(body, 0, 1);
            Controls.Add(root);
            Load += delegate { Reload(); };
        }

        private List<Choice> AthleteChoices()
        {
            List<Choice> list = new List<Choice>();
            string sql = "SELECT a.athlete_id, a.last_name, a.first_name, a.middle_name, " +
                         "(SELECT group_concat(t.team_name, '; ') FROM team_members tm JOIN teams t ON t.team_id=tm.team_id " +
                         " WHERE tm.athlete_id=a.athlete_id AND tm.left_on IS NULL) AS current_team " +
                         "FROM athletes a ORDER BY a.last_name, a.first_name";
            foreach (DataRow r in _db.Query(sql).Rows)
            {
                string fio = (Convert.ToString(r["last_name"]) + " " + Convert.ToString(r["first_name"]) + " " +
                              Convert.ToString(r["middle_name"])).Trim();
                if (r["current_team"] != DBNull.Value) fio += " · " + Convert.ToString(r["current_team"]);
                list.Add(new Choice(fio, r["athlete_id"]));
            }
            return list;
        }

        private List<Choice> RoleChoices()
        {
            List<Choice> list = new List<Choice>();
            list.Add(new Choice("Основной", "Основной"));
            list.Add(new Choice("Резерв", "Резерв"));
            return list;
        }

        private void Reload()
        {
            DataTable source = _db.Query(
                "SELECT m.athlete_id, m.joined_on, m.left_on, m.member_role, a.last_name, a.first_name, a.middle_name, a.gender " +
                "FROM team_members m JOIN athletes a ON a.athlete_id=m.athlete_id WHERE m.team_id=? " +
                "ORDER BY m.joined_on DESC, a.last_name, a.first_name", _teamId);
            DataTable table = new DataTable();
            table.Columns.Add("athlete_id", typeof(long));
            table.Columns.Add("joined_on");
            table.Columns.Add("left_on");
            table.Columns.Add("fio");
            table.Columns.Add("gender");
            table.Columns.Add("joined_text");
            table.Columns.Add("left_text");
            table.Columns.Add("member_role");
            foreach (DataRow r in source.Rows)
            {
                string fio = (Convert.ToString(r["last_name"]) + " " + Convert.ToString(r["first_name"]) + " " +
                              Convert.ToString(r["middle_name"])).Trim();
                table.Rows.Add(r["athlete_id"], r["joined_on"], r["left_on"], fio,
                    Convert.ToString(r["gender"]) == "M" ? "М" : "Ж",
                    InputRules.DateText(r["joined_on"]),
                    r["left_on"] == DBNull.Value ? "по н. вр." : InputRules.DateText(r["left_on"]),
                    r["member_role"]);
            }
            Ui.BindGrid(_grid, table, "athlete_id", "joined_on", "left_on");
            _grid.Columns["fio"].HeaderText = "Спортсмен";
            _grid.Columns["gender"].HeaderText = "Пол";
            _grid.Columns["joined_text"].HeaderText = "В составе с";
            _grid.Columns["left_text"].HeaderText = "По";
            _grid.Columns["member_role"].HeaderText = "Роль";
            _grid.Columns["fio"].FillWeight = 40;
            _grid.Columns["gender"].FillWeight = 10;
            _grid.Columns["joined_text"].FillWeight = 15;
            _grid.Columns["left_text"].FillWeight = 15;
            _grid.Columns["member_role"].FillWeight = 20;
        }

        private void AddMember()
        {
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Combo("athlete_id", "Спортсмен", true, AthleteChoices()));
            fields.Add(FieldSpec.Date("joined_on", "Дата включения", true));
            fields.Add(FieldSpec.Date("left_on", "Дата исключения", false));
            fields.Add(FieldSpec.Combo("member_role", "Роль", true, RoleChoices()));
            Dictionary<string, object> initial = new Dictionary<string, object>();
            initial["joined_on"] = DateTime.Today.ToString("yyyy-MM-dd");
            initial["member_role"] = "Основной";
            EditDialog dialog = new EditDialog("Включить в состав", _teamName, fields, initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                _db.Execute("INSERT INTO team_members (team_id, athlete_id, joined_on, left_on, member_role) VALUES (?, ?, ?, ?, ?)",
                    _teamId, dialog.Values["athlete_id"], dialog.Values["joined_on"], dialog.Values["left_on"], dialog.Values["member_role"]);
                Reload();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditMember()
        {
            if (_grid.CurrentRow == null) return;
            long athleteId = Convert.ToInt64(_grid.CurrentRow.Cells["athlete_id"].Value);
            string joined = Convert.ToString(_grid.CurrentRow.Cells["joined_on"].Value);
            DataRow row = _db.Query("SELECT * FROM team_members WHERE team_id=? AND athlete_id=? AND joined_on=?",
                _teamId, athleteId, joined).Rows[0];
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Combo("athlete_id", "Спортсмен", true, AthleteChoices()));
            fields.Add(FieldSpec.Date("joined_on", "Дата включения", true));
            fields.Add(FieldSpec.Date("left_on", "Дата исключения", false));
            fields.Add(FieldSpec.Combo("member_role", "Роль", true, RoleChoices()));
            EditDialog dialog = new EditDialog("Изменить запись состава", _teamName, fields, EditDialog.RowDictionary(row), null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                _db.Execute("UPDATE team_members SET athlete_id=?, joined_on=?, left_on=?, member_role=? " +
                            "WHERE team_id=? AND athlete_id=? AND joined_on=?",
                    dialog.Values["athlete_id"], dialog.Values["joined_on"], dialog.Values["left_on"], dialog.Values["member_role"],
                    _teamId, athleteId, joined);
                Reload();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void DeleteMember()
        {
            if (_grid.CurrentRow == null) return;
            long athleteId = Convert.ToInt64(_grid.CurrentRow.Cells["athlete_id"].Value);
            string joined = Convert.ToString(_grid.CurrentRow.Cells["joined_on"].Value);
            if (!Ui.Confirm(this, "Удалить запись о членстве в команде?")) return;
            try
            {
                _db.Execute("DELETE FROM team_members WHERE team_id=? AND athlete_id=? AND joined_on=?", _teamId, athleteId, joined);
                Reload();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка удаления", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
