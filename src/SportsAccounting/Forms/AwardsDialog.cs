using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class AwardsDialog : Form
    {
        private readonly Db _db;
        private readonly long _resultId;
        private readonly string _caption;
        private DataGridView _grid;

        public AwardsDialog(Db db, long resultId, string caption)
        {
            _db = db;
            _resultId = resultId;
            _caption = caption;
            Text = "Награды";
            Font = Theme.Font(9.5F, false);
            BackColor = Theme.Bg;
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(820, 480);
            ClientSize = new Size(940, 580);
            ShowInTaskbar = false;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(Ui.DialogHeader("Награды", caption), 0, 0);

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
            add.Click += delegate { AddAward(); };
            edit.Click += delegate { EditAward(); };
            delete.Click += delegate { DeleteAward(); };
            close.Click += delegate { Close(); };
            content.Controls.Add(Ui.Toolbar(add, edit, delete, close), 0, 0);
            _grid = Ui.CreateGrid();
            content.Controls.Add(_grid, 0, 1);
            body.Controls.Add(content);
            root.Controls.Add(body, 0, 1);
            Controls.Add(root);
            Load += delegate { Reload(); };
        }

        private void Reload()
        {
            DataTable source = _db.Query("SELECT award_id, award_type, award_title, awarded_on FROM awards WHERE result_id=? ORDER BY awarded_on, award_title", _resultId);
            DataTable table = new DataTable();
            table.Columns.Add("award_id", typeof(long)); table.Columns.Add("type"); table.Columns.Add("title"); table.Columns.Add("date");
            foreach (DataRow row in source.Rows)
                table.Rows.Add(row["award_id"], row["award_type"], row["award_title"], InputRules.DateText(row["awarded_on"]));
            Ui.BindGrid(_grid, table, "award_id");
            _grid.Columns["type"].HeaderText = "Тип";
            _grid.Columns["title"].HeaderText = "Наименование";
            _grid.Columns["date"].HeaderText = "Дата";
            _grid.Columns["type"].FillWeight = 25;
            _grid.Columns["title"].FillWeight = 55;
            _grid.Columns["date"].FillWeight = 20;
        }

        private List<FieldSpec> Fields()
        {
            List<Choice> types = new List<Choice>();
            foreach (string t in new string[] { "Медаль", "Диплом", "Кубок", "Приз" }) types.Add(new Choice(t, t));
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Combo("award_type", "Тип", true, types));
            fields.Add(FieldSpec.Text("award_title", "Наименование", true));
            fields.Add(FieldSpec.Date("awarded_on", "Дата награждения", true));
            return fields;
        }

        private void AddAward()
        {
            Dictionary<string, object> initial = new Dictionary<string, object>();
            initial["award_type"] = "Медаль"; initial["awarded_on"] = DateTime.Today.ToString("yyyy-MM-dd");
            EditDialog dialog = new EditDialog("Новая награда", _caption, Fields(), initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                _db.Execute("INSERT INTO awards (result_id, award_type, award_title, awarded_on) VALUES (?, ?, ?, ?)",
                    _resultId, dialog.Values["award_type"], dialog.Values["award_title"], dialog.Values["awarded_on"]);
                Reload();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditAward()
        {
            long? id = Ui.SelectedId(_grid, "award_id");
            if (!id.HasValue) return;
            DataRow row = _db.Query("SELECT * FROM awards WHERE award_id=?", id.Value).Rows[0];
            EditDialog dialog = new EditDialog("Изменить награду", _caption, Fields(), EditDialog.RowDictionary(row), null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                _db.Execute("UPDATE awards SET award_type=?, award_title=?, awarded_on=? WHERE award_id=?",
                    dialog.Values["award_type"], dialog.Values["award_title"], dialog.Values["awarded_on"], id.Value);
                Reload();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void DeleteAward()
        {
            long? id = Ui.SelectedId(_grid, "award_id");
            if (!id.HasValue) return;
            if (!Ui.Confirm(this, "Удалить запись о награде?")) return;
            try { _db.Execute("DELETE FROM awards WHERE award_id=?", id.Value); Reload(); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка удаления", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
