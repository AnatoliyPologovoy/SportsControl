using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class ResultsPage : BasePage
    {
        private ComboBox _competitionCombo;
        private ComboBox _eventCombo;
        private Label _infoLabel;
        private DataGridView _grid;
        private bool _loading;
        private DataRow _eventRow;

        public ResultsPage(Db db) : base(db, "Заявки и результаты",
            "Выберите вид программы, внесите результат — место и протокол будут сформированы автоматически") { }

        public override void ReloadData()
        {
            if (_competitionCombo == null) BuildUi();
            LoadCompetitions(null);
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.BackColor = Theme.Bg;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            CardPanel filterCard = new CardPanel();
            filterCard.Dock = DockStyle.Fill;
            filterCard.Padding = new Padding(12, 7, 12, 5);
            FlowLayoutPanel filter = new FlowLayoutPanel();
            filter.Dock = DockStyle.Fill;
            filter.WrapContents = false;
            filter.BackColor = Theme.Card;
            Label l1 = new Label(); l1.Text = "Соревнование"; l1.AutoSize = true; l1.ForeColor = Theme.Muted;
            l1.Margin = new Padding(0, 9, 8, 0); l1.Font = Theme.Font(9F, false);
            _competitionCombo = new ComboBox();
            _competitionCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _competitionCombo.Width = 470;
            _competitionCombo.Font = Theme.Font(9.5F, false);
            _competitionCombo.Margin = new Padding(0, 3, 13, 0);
            _competitionCombo.SelectedIndexChanged += delegate { if (!_loading) LoadEvents(null); };
            Label l2 = new Label(); l2.Text = "Вид программы"; l2.AutoSize = true; l2.ForeColor = Theme.Muted;
            l2.Margin = new Padding(0, 9, 8, 0); l2.Font = Theme.Font(9F, false);
            _eventCombo = new ComboBox();
            _eventCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _eventCombo.Width = 560;
            _eventCombo.Font = Theme.Font(9.5F, false);
            _eventCombo.Margin = new Padding(0, 3, 0, 0);
            _eventCombo.SelectedIndexChanged += delegate { if (!_loading) ReloadEntries(); };
            filter.Controls.Add(l1); filter.Controls.Add(_competitionCombo); filter.Controls.Add(l2); filter.Controls.Add(_eventCombo);
            filterCard.Controls.Add(filter);
            root.Controls.Add(filterCard, 0, 0);

            _infoLabel = new Label();
            _infoLabel.Dock = DockStyle.Fill;
            _infoLabel.AutoSize = false;
            _infoLabel.TextAlign = ContentAlignment.MiddleLeft;
            _infoLabel.Font = Theme.Font(9F, false);
            _infoLabel.ForeColor = Theme.Muted;
            _infoLabel.Text = "Выберите вид программы";
            _infoLabel.Padding = new Padding(2, 4, 0, 0);
            root.Controls.Add(_infoLabel, 0, 1);

            Button addEntry = Ui.PrimaryButton("Заявка");
            Button editEntry = Ui.ToolButton("Изменить");
            Button deleteEntry = Ui.DangerButton("Удалить");
            Button result = Ui.SecondaryButton("Результат");
            Button awards = Ui.ToolButton("Награды");
            Button protocol = Ui.ToolButton("Протокол HTML");
            addEntry.Click += delegate { AddEntry(); };
            editEntry.Click += delegate { EditEntry(); };
            deleteEntry.Click += delegate { DeleteEntry(); };
            result.Click += delegate { EditResult(); };
            awards.Click += delegate { OpenAwards(); };
            protocol.Click += delegate { OpenProtocol(); };
            FlowLayoutPanel tools = Ui.Toolbar(addEntry, editEntry, deleteEntry, result, awards);
            FlowLayoutPanel right = new FlowLayoutPanel();
            right.Dock = DockStyle.Top;
            right.AutoSize = true;
            right.FlowDirection = FlowDirection.RightToLeft;
            right.BackColor = Theme.Bg;
            right.Controls.Add(protocol);
            right.Margin = new Padding(0);
            Panel toolHost = new Panel();
            toolHost.Dock = DockStyle.Fill;
            toolHost.BackColor = Theme.Bg;
            tools.Dock = DockStyle.Left;
            right.Dock = DockStyle.Right;
            toolHost.Controls.Add(right);
            toolHost.Controls.Add(tools);
            root.Controls.Add(toolHost, 0, 2);

            _grid = Ui.CreateGrid();
            _grid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditResult(); };
            CardPanel gridCard = Ui.Card("Заявки и результаты", _grid);
            gridCard.Margin = new Padding(0);
            root.Controls.Add(gridCard, 0, 3);
            Content.Controls.Add(root);
        }

        private static long? ComboValue(ComboBox box)
        {
            if (box.SelectedItem == null) return null;
            Choice choice = box.SelectedItem as Choice;
            if (choice == null) return null;
            return Convert.ToInt64(choice.Value);
        }

        private void SelectComboValue(ComboBox box, long? value)
        {
            if (!value.HasValue) return;
            for (int i = 0; i < box.Items.Count; i++)
            {
                Choice choice = box.Items[i] as Choice;
                if (choice != null && Convert.ToInt64(choice.Value) == value.Value)
                {
                    box.SelectedIndex = i;
                    return;
                }
            }
        }

        private void LoadCompetitions(long? keepId)
        {
            DataTable comps = Db.Query("SELECT competition_id, title, start_date, status FROM competitions ORDER BY start_date DESC, competition_id DESC");
            List<Choice> choices = new List<Choice>();
            foreach (DataRow row in comps.Rows)
                choices.Add(new Choice(InputRules.DateText(row["start_date"]) + " · " + Convert.ToString(row["title"]) + " · " + Convert.ToString(row["status"]), row["competition_id"]));
            _loading = true;
            try
            {
                _competitionCombo.DataSource = choices;
                _competitionCombo.DisplayMember = "Text";
                _competitionCombo.ValueMember = "Value";
                long? target = keepId;
                if (!target.HasValue)
                {
                    object value = Db.Scalar("SELECT competition_id FROM v_competition_summary " +
                        "WHERE finished_count>0 ORDER BY entries_count DESC, start_date DESC LIMIT 1");
                    if (value != null) target = Convert.ToInt64(value);
                }
                if (target.HasValue) SelectComboValue(_competitionCombo, target);
                if (_competitionCombo.SelectedIndex < 0 && choices.Count > 0) _competitionCombo.SelectedIndex = 0;
            }
            finally { _loading = false; }
            LoadEvents(null);
        }

        private void LoadEvents(long? keepId)
        {
            long? cid = ComboValue(_competitionCombo);
            List<Choice> choices = new List<Choice>();
            if (cid.HasValue)
            {
                foreach (DataRow row in Db.Query("SELECT ev.event_id, ev.program_date, ev.start_time, ev.round, ev.gender, d.discipline_name " +
                                                 "FROM events ev JOIN disciplines d ON d.discipline_id=ev.discipline_id " +
                                                 "WHERE ev.competition_id=? ORDER BY ev.program_date, ev.start_time, ev.event_id", cid.Value).Rows)
                    choices.Add(new Choice(InputRules.DateText(row["program_date"]) + " · " + Convert.ToString(row["start_time"]) + " · " +
                        Convert.ToString(row["discipline_name"]) + " · " + InputRules.EventGenderShort(row["gender"]) + " · " + Convert.ToString(row["round"]), row["event_id"]));
            }
            _loading = true;
            try
            {
                _eventCombo.DataSource = choices;
                _eventCombo.DisplayMember = "Text";
                _eventCombo.ValueMember = "Value";
                if (keepId.HasValue) SelectComboValue(_eventCombo, keepId);
                if (_eventCombo.SelectedIndex < 0 && choices.Count > 0) _eventCombo.SelectedIndex = 0;
            }
            finally { _loading = false; }
            ReloadEntries();
        }

        private void ReloadEntries()
        {
            _eventRow = null;
            long? eid = ComboValue(_eventCombo);
            if (!eid.HasValue)
            {
                _grid.DataSource = null;
                _infoLabel.Text = "Выберите вид программы";
                return;
            }
            DataTable ev = Db.Query("SELECT ev.*, c.title AS competition_title, d.discipline_name, d.result_type, d.result_unit, d.sport_id " +
                "FROM events ev JOIN competitions c ON c.competition_id=ev.competition_id JOIN disciplines d ON d.discipline_id=ev.discipline_id " +
                "WHERE ev.event_id=?", eid.Value);
            if (ev.Rows.Count == 0) return;
            _eventRow = ev.Rows[0];
            DataTable source = Db.Query(
                "SELECT en.entry_id, en.bib_no, en.status AS entry_status, en.athlete_id, en.team_id, " +
                "a.last_name, a.first_name, a.middle_name, t.team_name, r.result_id, r.result_value, r.penalty_points, " +
                "r.status AS result_status, p.place, en.application_date " +
                "FROM entries en JOIN athletes a ON a.athlete_id=en.athlete_id JOIN teams t ON t.team_id=en.team_id " +
                "LEFT JOIN results r ON r.entry_id=en.entry_id LEFT JOIN v_event_protocol p ON p.entry_id=en.entry_id " +
                "WHERE en.event_id=? ORDER BY CASE WHEN p.place IS NULL THEN 1 ELSE 0 END, p.place, " +
                "CASE WHEN en.bib_no IS NULL THEN 1 ELSE 0 END, en.bib_no, a.last_name, a.first_name", eid.Value);
            DataTable table = new DataTable();
            table.Columns.Add("entry_id", typeof(long));
            table.Columns.Add("result_id");
            table.Columns.Add("place"); table.Columns.Add("bib_no"); table.Columns.Add("athlete");
            table.Columns.Add("team"); table.Columns.Add("result_text"); table.Columns.Add("penalty_text");
            table.Columns.Add("result_status"); table.Columns.Add("entry_status");
            int finished = 0;
            foreach (DataRow r in source.Rows)
            {
                string fio = (Convert.ToString(r["last_name"]) + " " + Convert.ToString(r["first_name"]) + " " +
                              Convert.ToString(r["middle_name"])).Trim();
                bool counted = Convert.ToString(r["result_status"]) == "Засчитан";
                if (counted) finished++;
                table.Rows.Add(r["entry_id"], r["result_id"], r["place"] == DBNull.Value ? DBNull.Value : (object)r["place"],
                    r["bib_no"] == DBNull.Value ? DBNull.Value : (object)r["bib_no"], fio, r["team_name"],
                    InputRules.FormatResult(r["result_value"], Convert.ToString(_eventRow["result_type"]), Convert.ToString(_eventRow["result_unit"])),
                    InputRules.FormatPenalty(r["penalty_points"]), r["result_status"] == DBNull.Value ? DBNull.Value : (object)r["result_status"],
                    r["entry_status"]);
            }
            Ui.BindGrid(_grid, table, "entry_id", "result_id");
            _grid.Columns["place"].HeaderText = "Место";
            _grid.Columns["bib_no"].HeaderText = "№";
            _grid.Columns["athlete"].HeaderText = "Спортсмен";
            _grid.Columns["team"].HeaderText = "Команда";
            _grid.Columns["result_text"].HeaderText = "Результат";
            _grid.Columns["penalty_text"].HeaderText = "Штраф";
            _grid.Columns["result_status"].HeaderText = "Статус результата";
            _grid.Columns["entry_status"].HeaderText = "Заявка";
            _grid.Columns["athlete"].FillWeight = 28;
            _grid.Columns["team"].FillWeight = 26;
            _grid.Columns["place"].FillWeight = 8;
            _grid.Columns["bib_no"].FillWeight = 5;
            _grid.Columns["result_text"].FillWeight = 16;
            _grid.Columns["penalty_text"].FillWeight = 7;
            _grid.Columns["result_status"].FillWeight = 17;
            _grid.Columns["entry_status"].FillWeight = 10;
            _infoLabel.Text = Convert.ToString(_eventRow["discipline_name"]) + " · " + InputRules.DateText(_eventRow["program_date"]) +
                " " + Convert.ToString(_eventRow["start_time"]) + " · " + Convert.ToString(_eventRow["status"]) +
                " · заявок: " + source.Rows.Count + ", результатов: " + finished;
        }

        private void AddEntry()
        {
            long? eid = ComboValue(_eventCombo);
            if (!eid.HasValue || _eventRow == null) return;
            if (Convert.ToString(_eventRow["status"]) == "Отменён")
            {
                MessageBox.Show(this, "Вид программы отменён — заявки не принимаются.", "Заявка", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DataTable eligible = Db.Query(
                "SELECT DISTINCT a.athlete_id, a.last_name, a.first_name, a.middle_name, tm.team_id, t.team_name " +
                "FROM athletes a JOIN team_members tm ON tm.athlete_id=a.athlete_id JOIN teams t ON t.team_id=tm.team_id " +
                "JOIN events ev ON ev.event_id=? JOIN disciplines d ON d.discipline_id=ev.discipline_id " +
                "WHERE t.sport_id=d.sport_id AND tm.joined_on<=ev.program_date AND (tm.left_on IS NULL OR tm.left_on>=ev.program_date) " +
                "AND (ev.gender='MIX' OR a.gender=ev.gender) AND (ev.gender='MIX' OR t.gender='MIX' OR t.gender=ev.gender) " +
                "AND NOT EXISTS (SELECT 1 FROM entries en WHERE en.event_id=ev.event_id AND en.athlete_id=a.athlete_id) " +
                "ORDER BY a.last_name, a.first_name", eid.Value);
            if (eligible.Rows.Count == 0)
            {
                MessageBox.Show(this, "Нет доступных спортсменов: все уже заявлены либо не совпадают вид спорта, пол или состав команды.", "Заявка", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Dictionary<long, long> teamByAthlete = new Dictionary<long, long>();
            List<Choice> athletes = new List<Choice>();
            foreach (DataRow row in eligible.Rows)
            {
                string fio = (Convert.ToString(row["last_name"]) + " " + Convert.ToString(row["first_name"]) + " " +
                              Convert.ToString(row["middle_name"])).Trim();
                long aid = Convert.ToInt64(row["athlete_id"]);
                teamByAthlete[aid] = Convert.ToInt64(row["team_id"]);
                athletes.Add(new Choice(fio + " — " + Convert.ToString(row["team_name"]), row["athlete_id"]));
            }
            List<Choice> statuses = new List<Choice>();
            statuses.Add(new Choice("Заявлена", "Заявлена")); statuses.Add(new Choice("Подтверждена", "Подтверждена"));
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Combo("athlete_id", "Спортсмен", true, athletes));
            fields.Add(FieldSpec.Date("application_date", "Дата заявки", true));
            fields.Add(FieldSpec.Int("bib_no", "Номер (bib)", false));
            fields.Add(FieldSpec.Combo("status", "Статус заявки", true, statuses));
            fields.Add(FieldSpec.Memo("note", "Примечание"));

            DateTime eventDate = InputRules.DateOrNull(_eventRow["program_date"]).Value;
            DateTime appDate = eventDate >= DateTime.Today ? DateTime.Today : eventDate.AddDays(-7);
            long bib = Convert.ToInt64(Db.Scalar("SELECT COALESCE(MAX(bib_no),0) FROM entries WHERE event_id=?", eid.Value)) + 1;
            Dictionary<string, object> initial = new Dictionary<string, object>();
            initial["application_date"] = appDate.ToString("yyyy-MM-dd"); initial["bib_no"] = bib; initial["status"] = "Подтверждена";
            EditDialog dialog = new EditDialog("Новая заявка", Convert.ToString(_eventRow["discipline_name"]) + " · " + InputRules.DateText(_eventRow["program_date"]),
                fields, initial, null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long aid = Convert.ToInt64(dialog.Values["athlete_id"]);
                Db.Execute("INSERT INTO entries (event_id, athlete_id, team_id, application_date, bib_no, status, note) VALUES (?, ?, ?, ?, ?, ?, ?)",
                    eid.Value, aid, teamByAthlete[aid], dialog.Values["application_date"], dialog.Values["bib_no"], dialog.Values["status"], dialog.Values["note"]);
                ReloadEntries();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private long? SelectedEntryId()
        {
            return Ui.SelectedId(_grid, "entry_id");
        }

        private void EditEntry()
        {
            long? id = SelectedEntryId();
            if (!id.HasValue) return;
            DataTable detail = Db.Query("SELECT en.*, a.last_name, a.first_name, a.middle_name, t.team_name FROM entries en " +
                "JOIN athletes a ON a.athlete_id=en.athlete_id JOIN teams t ON t.team_id=en.team_id WHERE en.entry_id=?", id.Value);
            DataRow row = detail.Rows[0];
            List<Choice> statuses = new List<Choice>();
            foreach (string s in new string[] { "Заявлена", "Подтверждена", "Снята" }) statuses.Add(new Choice(s, s));
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Date("application_date", "Дата заявки", true));
            fields.Add(FieldSpec.Int("bib_no", "Номер (bib)", false));
            fields.Add(FieldSpec.Combo("status", "Статус заявки", true, statuses));
            fields.Add(FieldSpec.Memo("note", "Примечание"));
            string intro = (Convert.ToString(row["last_name"]) + " " + Convert.ToString(row["first_name"]) + " " +
                            Convert.ToString(row["middle_name"])).Trim() + " · " + Convert.ToString(row["team_name"]);
            EditDialog dialog = new EditDialog("Редактирование заявки", intro, fields, EditDialog.RowDictionary(row), null);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                Db.Execute("UPDATE entries SET application_date=?, bib_no=?, status=?, note=? WHERE entry_id=?",
                    dialog.Values["application_date"], dialog.Values["bib_no"], dialog.Values["status"], dialog.Values["note"], id.Value);
                ReloadEntries();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void DeleteEntry()
        {
            long? id = SelectedEntryId();
            if (!id.HasValue) return;
            object resultId = _grid.CurrentRow.Cells["result_id"].Value;
            string text = "Удалить заявку?";
            if (resultId != null && resultId != DBNull.Value) text += "\n\nВнесённый результат и награды также будут удалены.";
            if (!Ui.Confirm(this, text)) return;
            try { Db.Execute("DELETE FROM entries WHERE entry_id=?", id.Value); ReloadEntries(); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка удаления", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void EditResult()
        {
            long? id = SelectedEntryId();
            if (!id.HasValue) return;
            DataTable entry = Db.Query("SELECT en.entry_id, en.status AS entry_status, a.last_name, a.first_name, a.middle_name " +
                "FROM entries en JOIN athletes a ON a.athlete_id=en.athlete_id WHERE en.entry_id=?", id.Value);
            DataTable result = Db.Query("SELECT result_id, result_value, penalty_points, status, note FROM results WHERE entry_id=?", id.Value);
            DataRow e = entry.Rows[0];
            DataRow r = result.Rows.Count == 0 ? null : result.Rows[0];
            string fio = (Convert.ToString(e["last_name"]) + " " + Convert.ToString(e["first_name"]) + " " +
                          Convert.ToString(e["middle_name"])).Trim();
            ResultDialog dialog = new ResultDialog(fio, Convert.ToString(_eventRow["discipline_name"]),
                InputRules.DateText(_eventRow["program_date"]), Convert.ToString(_eventRow["result_type"]),
                Convert.ToString(_eventRow["result_unit"]), r == null ? null : r["result_value"],
                r == null ? "Засчитан" : Convert.ToString(r["status"]),
                r == null ? 0 : r["penalty_points"], r == null ? String.Empty : Convert.ToString(r["note"]));
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                if (r == null)
                    Db.Execute("INSERT INTO results (entry_id, result_value, penalty_points, status, note, recorded_at) VALUES (?, ?, ?, ?, ?, datetime('now'))",
                        id.Value, dialog.ResultValue, dialog.PenaltyPoints, dialog.ResultStatus, dialog.Note);
                else
                    Db.Execute("UPDATE results SET result_value=?, penalty_points=?, status=?, note=?, recorded_at=datetime('now') WHERE result_id=?",
                        dialog.ResultValue, dialog.PenaltyPoints, dialog.ResultStatus, dialog.Note, r["result_id"]);
                ReloadEntries();
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OpenAwards()
        {
            if (_grid.CurrentRow == null) return;
            object rid = _grid.CurrentRow.Cells["result_id"].Value;
            if (rid == null || rid == DBNull.Value)
            {
                MessageBox.Show(this, "Сначала внесите результат.", "Награды", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string caption = InputRules.NullText(_grid.CurrentRow.Cells["athlete"].Value) + " · " + Convert.ToString(_eventRow["discipline_name"]);
            using (AwardsDialog dialog = new AwardsDialog(Db, Convert.ToInt64(rid), caption))
                dialog.ShowDialog(this);
        }

        private void OpenProtocol()
        {
            long? eid = ComboValue(_eventCombo);
            if (!eid.HasValue) return;
            try
            {
                string path = ProtocolService.Export(Db, eid.Value);
                try { Process.Start(path); } catch { }
                MessageBox.Show(this, "Протокол сохранён:\n" + path, "Протокол", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Протокол", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
