using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class TeamCoachesDialog : Form
    {
        private readonly Db _db;
        private readonly long _teamId;
        private readonly string _teamName;
        private DataGridView _grid;

        public TeamCoachesDialog(Db db, long teamId, string teamName)
        {
            _db = db;
            _teamId = teamId;
            _teamName = teamName;
            Text = "Тренеры команды";
            Font = Theme.Font(9.5F, false);
            BackColor = Theme.Bg;
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(960, 540);
            ClientSize = new Size(1100, 640);
            ShowInTaskbar = false;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(Ui.DialogHeader("Тренеры команды", teamName + " · периоды назначений"), 0, 0);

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
            add.Click += delegate { AddAssignment(); };
            edit.Click += delegate { EditAssignment(); };
            delete.Click += delegate { DeleteAssignment(); };
            close.Click += delegate { Close(); };
            content.Controls.Add(Ui.Toolbar(add, edit, delete, close), 0, 0);
            _grid = Ui.CreateGrid();
            content.Controls.Add(_grid, 0, 1);
            body.Controls.Add(content);
            root.Controls.Add(body, 0, 1);
            Controls.Add(root);
            Load += delegate { Reload(); };
        }

        private List<Choice> CoachChoices()
        {
            List<Choice> list = new List<Choice>();
            foreach (DataRow r in _db.Query("SELECT coach_id, last_name, first_name, middle_name FROM coaches ORDER BY last_name, first_name").Rows)
            {
                string fio = (Convert.ToString(r["last_name"]) + " " + Convert.ToString(r["first_name"]) + " " +
                              Convert.ToString(r["middle_name"])).Trim();
                list.Add(new Choice(fio, r["coach_id"]));
            }
            return list;
        }

        private List<Choice> RoleChoices()
        {
            List<Choice> list = new List<Choice>();
            foreach (string r in new string[] { "Главный тренер", "Тренер", "Тренер по ОФП" }) list.Add(new Choice(r, r));
            return list;
        }

        private void Reload()
        {
            DataTable source = _db.Query(
                "SELECT tc.coach_id, tc.start_date, tc.end_date, tc.coach_role, c.last_name, c.first_name, c.middle_name " +
                "FROM team_coaches tc JOIN coaches c ON c.coach_id=tc.coach_id WHERE tc.team_id=? " +
                "ORDER BY tc.start_date DESC, c.last_name, c.first_name", _teamId);
            DataTable table = new DataTable();
            table.Columns.Add("coach_id", typeof(long));
            table.Columns.Add("start_date");
            table.Columns.Add("end_date");
            table.Columns.Add("fio");
            table.Columns.Add("role");
            table.Columns.Add("start_text");
            table.Columns.Add("end_text");
            foreach (DataRow r in source.Rows)
                table.Rows.Add(r["coach_id"], r["start_date"], r["end_date"],
                    (Convert.ToString(r["last_name"]) + " " + Convert.ToString(r["first_name"]) + " " +
                     Convert.ToString(r["middle_name"])).Trim(), r["coach_role"],
                    InputRules.DateText(r["start_date"]),
                    r["end_date"] == DBNull.Value ? "по н. вр." : InputRules.DateText(r["end_date"]));
            Ui.BindGrid(_grid, table, "coach_id", "start_date", "end_date");
            _grid.Columns["fio"].HeaderText = "Тренер";
            _grid.Columns["role"].HeaderText = "Роль";
            _grid.Columns["start_text"].HeaderText = "С";
            _grid.Columns["end_text"].HeaderText = "По";
            _grid.Columns["fio"].FillWeight = 45;
            _grid.Columns["role"].FillWeight = 25;
            _grid.Columns["start_text"].FillWeight = 15;
            _grid.Columns["end_text"].FillWeight = 15;
        }

        private List<FieldSpec> Fields()
        {
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Combo("coach_id", "Тренер", true, CoachChoices()));
            fields.Add(FieldSpec.Combo("coach_role", "Роль", true, RoleChoices()));
            fields.Add(FieldSpec.Date("start_date", "Назначен с", true));
            fields.Add(FieldSpec.Date("end_date", "Освобождён с", false));
            return fields;
        }

        private void AddAssignment()
        {
            Dictionary<string, object> initial = new Dictionary<string, object>();
            initial["start_date"] = DateTime.Today.ToString("yyyy-MM-dd"); initial["coach_role"] = "Тренер";
            EditDialog dialog = new EditDialog("Назначить тренера", _teamName, Fields(), initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                _db.Execute("INSERT INTO team_coaches (team_id, coach_id, coach_role, start_date, end_date) VALUES (?, ?, ?, ?, ?)",
                    _teamId, dialog.Values["coach_id"], dialog.Values["coach_role"], dialog.Values["start_date"], dialog.Values["end_date"]);
                Reload();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditAssignment()
        {
            if (_grid.CurrentRow == null) return;
            long coachId = Convert.ToInt64(_grid.CurrentRow.Cells["coach_id"].Value);
            string start = Convert.ToString(_grid.CurrentRow.Cells["start_date"].Value);
            DataRow row = _db.Query("SELECT * FROM team_coaches WHERE team_id=? AND coach_id=? AND start_date=?",
                _teamId, coachId, start).Rows[0];
            EditDialog dialog = new EditDialog("Изменить назначение", _teamName, Fields(), EditDialog.RowDictionary(row), null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                _db.Execute("UPDATE team_coaches SET coach_id=?, coach_role=?, start_date=?, end_date=? " +
                            "WHERE team_id=? AND coach_id=? AND start_date=?",
                    dialog.Values["coach_id"], dialog.Values["coach_role"], dialog.Values["start_date"], dialog.Values["end_date"],
                    _teamId, coachId, start);
                Reload();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void DeleteAssignment()
        {
            if (_grid.CurrentRow == null) return;
            long coachId = Convert.ToInt64(_grid.CurrentRow.Cells["coach_id"].Value);
            string start = Convert.ToString(_grid.CurrentRow.Cells["start_date"].Value);
            if (!Ui.Confirm(this, "Удалить запись о тренерском назначении?")) return;
            try
            {
                _db.Execute("DELETE FROM team_coaches WHERE team_id=? AND coach_id=? AND start_date=?", _teamId, coachId, start);
                Reload();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка удаления", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
