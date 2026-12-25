using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class CompetitionsPage : BasePage
    {
        private DataGridView _competitionsGrid;
        private DataGridView _eventsGrid;
        private Label _eventsCaption;
        private bool _binding;

        public CompetitionsPage(Db db) : base(db, "Соревнования и виды программы",
            "Календарь турниров, дисциплины, этапы и категории участников") { }

        public override void ReloadData()
        {
            if (_competitionsGrid == null) BuildUi();
            ReloadCompetitions(null);
        }

        private void BuildUi()
        {
            TableLayoutPanel split = new TableLayoutPanel();
            split.Dock = DockStyle.Fill;
            split.ColumnCount = 2;
            split.RowCount = 1;
            split.BackColor = Theme.Bg;
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46f));

            _competitionsGrid = Ui.CreateGrid();
            Button addComp = Ui.PrimaryButton("Добавить");
            Button editComp = Ui.ToolButton("Изменить");
            Button deleteComp = Ui.DangerButton("Удалить");
            addComp.Click += delegate { ShowCompetitionEditor(null); };
            editComp.Click += delegate { EditCompetition(); };
            deleteComp.Click += delegate { DeleteCompetition(); };
            _competitionsGrid.SelectionChanged += delegate { if (!_binding) ReloadEvents(null); };
            _competitionsGrid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditCompetition(); };
            CardPanel left = Ui.Card("Соревнования", _competitionsGrid, addComp, editComp, deleteComp);
            left.Margin = new Padding(0, 0, 7, 0);
            split.Controls.Add(left, 0, 0);

            Panel rightBody = new Panel();
            rightBody.Dock = DockStyle.Fill;
            rightBody.BackColor = Theme.Card;
            TableLayoutPanel rightLayout = new TableLayoutPanel();
            rightLayout.Dock = DockStyle.Fill;
            rightLayout.ColumnCount = 1;
            rightLayout.RowCount = 2;
            rightLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _eventsCaption = new Label();
            _eventsCaption.Dock = DockStyle.Top;
            _eventsCaption.AutoSize = false;
            _eventsCaption.Height = 42;
            _eventsCaption.Font = Theme.Font(9F, false);
            _eventsCaption.ForeColor = Theme.Muted;
            _eventsCaption.Text = "Выберите соревнование";
            _eventsCaption.Padding = new Padding(0, 0, 0, 4);
            rightLayout.Controls.Add(_eventsCaption, 0, 0);
            _eventsGrid = Ui.CreateGrid();
            rightLayout.Controls.Add(_eventsGrid, 0, 1);
            rightBody.Controls.Add(rightLayout);

            Button addEvent = Ui.PrimaryButton("Добавить");
            Button editEvent = Ui.ToolButton("Изменить");
            Button deleteEvent = Ui.DangerButton("Удалить");
            addEvent.Click += delegate { ShowEventEditor(null); };
            editEvent.Click += delegate { EditEvent(); };
            deleteEvent.Click += delegate { DeleteEvent(); };
            _eventsGrid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) EditEvent(); };
            CardPanel right = Ui.Card("Виды программы", rightBody, addEvent, editEvent, deleteEvent);
            right.Margin = new Padding(7, 0, 0, 0);
            split.Controls.Add(right, 1, 0);
            Content.Controls.Add(split);
        }

        private void ReloadCompetitions(long? selectId)
        {
            DataTable source = Db.Query(
                "SELECT competition_id, title, start_date, end_date, city, level, status, events_count " +
                "FROM v_competition_summary ORDER BY start_date DESC, competition_id DESC");
            DataTable table = new DataTable();
            table.Columns.Add("competition_id", typeof(long));
            table.Columns.Add("period"); table.Columns.Add("title"); table.Columns.Add("city");
            table.Columns.Add("level"); table.Columns.Add("status"); table.Columns.Add("events_count");
            foreach (DataRow row in source.Rows)
                table.Rows.Add(row["competition_id"], InputRules.PeriodText(row["start_date"], row["end_date"]),
                    row["title"], row["city"], row["level"], row["status"], row["events_count"]);
            _binding = true;
            try
            {
                Ui.BindGrid(_competitionsGrid, table, "competition_id");
                _competitionsGrid.Columns["period"].HeaderText = "Период";
                _competitionsGrid.Columns["title"].HeaderText = "Соревнование";
                _competitionsGrid.Columns["city"].HeaderText = "Город";
                _competitionsGrid.Columns["level"].HeaderText = "Уровень";
                _competitionsGrid.Columns["status"].HeaderText = "Статус";
                _competitionsGrid.Columns["events_count"].HeaderText = "Видов";
                _competitionsGrid.Columns["level"].Visible = false;
                _competitionsGrid.Columns["title"].FillWeight = 48;
                _competitionsGrid.Columns["period"].FillWeight = 23;
                _competitionsGrid.Columns["city"].FillWeight = 13;
                _competitionsGrid.Columns["status"].FillWeight = 15;
                _competitionsGrid.Columns["events_count"].FillWeight = 10;
                long? target = selectId;
                if (!target.HasValue)
                {
                    object candidate = Db.Scalar("SELECT competition_id FROM v_competition_summary " +
                        "WHERE status='Завершено' ORDER BY events_count DESC, start_date DESC LIMIT 1");
                    if (candidate != null) target = Convert.ToInt64(candidate);
                    if (!target.HasValue && table.Rows.Count > 0) target = Convert.ToInt64(table.Rows[0]["competition_id"]);
                }
                if (target.HasValue) Ui.SelectRow(_competitionsGrid, "competition_id", target.Value);
            }
            finally { _binding = false; }
            ReloadEvents(null);
        }

        private long? SelectedCompId()
        {
            return Ui.SelectedId(_competitionsGrid, "competition_id");
        }

        private void ReloadEvents(long? selectId)
        {
            long? compId = SelectedCompId();
            if (!compId.HasValue)
            {
                _eventsGrid.DataSource = null;
                _eventsCaption.Text = "Выберите соревнование";
                return;
            }
            DataRow comp = Db.Query(
                "SELECT c.title, c.start_date, c.end_date, c.venue, c.organizer_id, o.short_name FROM competitions c " +
                "JOIN organizations o ON o.organization_id=c.organizer_id WHERE c.competition_id=?", compId.Value).Rows[0];
            _eventsCaption.Text = Convert.ToString(comp["title"]) + "  ·  " + InputRules.DateText(comp["start_date"]) +
                                  "–" + InputRules.DateText(comp["end_date"]) + "  ·  " + Convert.ToString(comp["venue"]);
            DataTable source = Db.Query(
                "SELECT ev.event_id, ev.program_date, ev.start_time, ev.round, ev.gender, ev.status, d.discipline_name, " +
                "(SELECT COUNT(*) FROM entries en WHERE en.event_id=ev.event_id) AS entries_count " +
                "FROM events ev JOIN disciplines d ON d.discipline_id=ev.discipline_id " +
                "WHERE ev.competition_id=? ORDER BY ev.program_date, ev.start_time, ev.event_id", compId.Value);
            DataTable table = new DataTable();
            table.Columns.Add("event_id", typeof(long)); table.Columns.Add("date"); table.Columns.Add("time");
            table.Columns.Add("name"); table.Columns.Add("gender"); table.Columns.Add("entries_count"); table.Columns.Add("status");
            foreach (DataRow row in source.Rows)
                table.Rows.Add(row["event_id"], InputRules.DateText(row["program_date"]), row["start_time"],
                    Convert.ToString(row["discipline_name"]) + " · " + Convert.ToString(row["round"]),
                    InputRules.EventGenderShort(row["gender"]), row["entries_count"], row["status"]);
            _binding = true;
            try
            {
                Ui.BindGrid(_eventsGrid, table, "event_id");
                _eventsGrid.Columns["date"].HeaderText = "Дата";
                _eventsGrid.Columns["time"].HeaderText = "Время";
                _eventsGrid.Columns["name"].HeaderText = "Дисциплина · этап";
                _eventsGrid.Columns["gender"].HeaderText = "Кат.";
                _eventsGrid.Columns["entries_count"].HeaderText = "Заявок";
                _eventsGrid.Columns["status"].HeaderText = "Статус";
                _eventsGrid.Columns["name"].FillWeight = 40;
                _eventsGrid.Columns["date"].FillWeight = 22;
                _eventsGrid.Columns["time"].FillWeight = 7;
                _eventsGrid.Columns["gender"].FillWeight = 9;
                _eventsGrid.Columns["entries_count"].FillWeight = 8;
                _eventsGrid.Columns["status"].FillWeight = 15;
                if (selectId.HasValue) Ui.SelectRow(_eventsGrid, "event_id", selectId.Value);
            }
            finally { _binding = false; }
        }

        private List<Choice> OrgChoices()
        {
            List<Choice> list = new List<Choice>();
            foreach (DataRow r in Db.Query("SELECT organization_id, short_name FROM organizations ORDER BY short_name").Rows)
                list.Add(new Choice(Convert.ToString(r["short_name"]), r["organization_id"]));
            return list;
        }

        private List<Choice> DisciplineChoices()
        {
            List<Choice> list = new List<Choice>();
            foreach (DataRow r in Db.Query("SELECT d.discipline_id, s.sport_name, d.discipline_name FROM disciplines d " +
                                           "JOIN sports s ON s.sport_id=d.sport_id ORDER BY s.sport_name, d.discipline_name").Rows)
                list.Add(new Choice(Convert.ToString(r["sport_name"]) + " — " + Convert.ToString(r["discipline_name"]), r["discipline_id"]));
            return list;
        }

        private List<Choice> OptionChoices(params string[] values)
        {
            List<Choice> list = new List<Choice>();
            for (int i = 0; i < values.Length; i++) list.Add(new Choice(values[i], values[i]));
            return list;
        }

        private List<Choice> EventGenderChoices()
        {
            List<Choice> list = new List<Choice>();
            list.Add(new Choice("Мужчины", "M"));
            list.Add(new Choice("Женщины", "F"));
            list.Add(new Choice("Смешанная категория", "MIX"));
            return list;
        }

        private void ShowCompetitionEditor(DataRow row)
        {
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Text("title", "Название", true));
            fields.Add(FieldSpec.Date("start_date", "Дата начала", true));
            fields.Add(FieldSpec.Date("end_date", "Дата окончания", true));
            fields.Add(FieldSpec.Text("city", "Город", true));
            fields.Add(FieldSpec.Text("venue", "Место проведения", true));
            fields.Add(FieldSpec.Combo("level", "Уровень", true,
                OptionChoices("Университетский", "Городской", "Региональный", "Межрегиональный")));
            fields.Add(FieldSpec.Combo("status", "Статус", true, OptionChoices("Планируется", "Проводится", "Завершено", "Отменено")));
            fields.Add(FieldSpec.Combo("organizer_id", "Организатор", true, OrgChoices()));
            fields.Add(FieldSpec.Memo("description", "Описание"));
            Dictionary<string, object> initial = row == null ? new Dictionary<string, object>() : EditDialog.RowDictionary(row);
            if (row == null)
            {
                initial["start_date"] = DateTime.Today.ToString("yyyy-MM-dd");
                initial["end_date"] = DateTime.Today.ToString("yyyy-MM-dd");
                initial["city"] = "Донецк"; initial["level"] = "Университетский"; initial["status"] = "Планируется";
            }
            EditDialog dialog = new EditDialog(row == null ? "Новое соревнование" : "Редактирование соревнования",
                "Дата вида программы должна входить в период соревнования.", fields, initial, ValidateCompetition);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long id;
                if (row == null)
                    id = Db.Insert("INSERT INTO competitions (title, start_date, end_date, city, venue, level, status, organizer_id, description) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)",
                        dialog.Values["title"], dialog.Values["start_date"], dialog.Values["end_date"], dialog.Values["city"],
                        dialog.Values["venue"], dialog.Values["level"], dialog.Values["status"], dialog.Values["organizer_id"], dialog.Values["description"]);
                else
                {
                    id = Convert.ToInt64(row["competition_id"]);
                    Db.Execute("UPDATE competitions SET title=?, start_date=?, end_date=?, city=?, venue=?, level=?, status=?, organizer_id=?, description=? WHERE competition_id=?",
                        dialog.Values["title"], dialog.Values["start_date"], dialog.Values["end_date"], dialog.Values["city"],
                        dialog.Values["venue"], dialog.Values["level"], dialog.Values["status"], dialog.Values["organizer_id"], dialog.Values["description"], id);
                }
                ReloadCompetitions(id);
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private string ValidateCompetition(Dictionary<string, object> v)
        {
            string start = Convert.ToString(v["start_date"]);
            string end = Convert.ToString(v["end_date"]);
            if (String.CompareOrdinal(end, start) < 0) return "Дата окончания не может быть раньше даты начала.";
            return null;
        }

        private void EditCompetition()
        {
            long? id = SelectedCompId();
            if (!id.HasValue) return;
            ShowCompetitionEditor(Db.Query("SELECT * FROM competitions WHERE competition_id=?", id.Value).Rows[0]);
        }

        private void DeleteCompetition()
        {
            long? id = SelectedCompId();
            if (!id.HasValue) return;
            DataRow row = Db.Query("SELECT title, events_count, entries_count, finished_count FROM v_competition_summary WHERE competition_id=?", id.Value).Rows[0];
            if (!Ui.Confirm(this, "Удалить соревнование «" + row["title"] + "»?\n\nБудут удалены виды программы: " +
                row["events_count"] + ", заявки: " + row["entries_count"] + ", итоговые результаты: " + row["finished_count"] + ".")) return;
            try { Db.Execute("DELETE FROM competitions WHERE competition_id=?", id.Value); ReloadCompetitions(null); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Не удалось удалить", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ShowEventEditor(DataRow row)
        {
            long? compId = SelectedCompId();
            if (!compId.HasValue) return;
            List<FieldSpec> fields = new List<FieldSpec>();
            fields.Add(FieldSpec.Combo("discipline_id", "Дисциплина", true, DisciplineChoices()));
            fields.Add(FieldSpec.Date("program_date", "Дата проведения", true));
            fields.Add(FieldSpec.Text("round", "Этап / раунд", true));
            fields.Add(FieldSpec.Combo("gender", "Категория", true, EventGenderChoices()));
            fields.Add(FieldSpec.Text("start_time", "Время начала", true));
            fields.Add(FieldSpec.Combo("status", "Статус", true, OptionChoices("Запланирован", "Открыт для заявок", "Завершён", "Отменён")));
            Dictionary<string, object> initial = row == null ? new Dictionary<string, object>() : EditDialog.RowDictionary(row);
            if (row == null)
            {
                DataRow comp = Db.Query("SELECT start_date FROM competitions WHERE competition_id=?", compId.Value).Rows[0];
                initial["program_date"] = comp["start_date"]; initial["round"] = "Финал";
                initial["gender"] = "MIX"; initial["start_time"] = "10:00"; initial["status"] = "Запланирован";
            }
            EditDialog dialog = new EditDialog(row == null ? "Новый вид программы" : "Редактирование вида программы",
                "Дата вида программы должна входить в период соревнования.", fields, initial, ValidateEvent);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                long id;
                if (row == null)
                    id = Db.Insert("INSERT INTO events (competition_id, discipline_id, program_date, round, gender, start_time, status) VALUES (?, ?, ?, ?, ?, ?, ?)",
                        compId.Value, dialog.Values["discipline_id"], dialog.Values["program_date"], dialog.Values["round"],
                        dialog.Values["gender"], dialog.Values["start_time"], dialog.Values["status"]);
                else
                {
                    id = Convert.ToInt64(row["event_id"]);
                    Db.Execute("UPDATE events SET discipline_id=?, program_date=?, round=?, gender=?, start_time=?, status=? WHERE event_id=? AND competition_id=?",
                        dialog.Values["discipline_id"], dialog.Values["program_date"], dialog.Values["round"],
                        dialog.Values["gender"], dialog.Values["start_time"], dialog.Values["status"], id, compId.Value);
                }
                ReloadEvents(id);
            }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private string ValidateEvent(Dictionary<string, object> v)
        {
            string time = Convert.ToString(v["start_time"]);
            TimeSpan ts;
            if (!TimeSpan.TryParseExact(time, "hh\\:mm", null, out ts)) return "Время начала указывайте в формате ЧЧ:ММ.";
            return null;
        }

        private void EditEvent()
        {
            long? id = Ui.SelectedId(_eventsGrid, "event_id");
            if (!id.HasValue) return;
            ShowEventEditor(Db.Query("SELECT * FROM events WHERE event_id=?", id.Value).Rows[0]);
        }

        private void DeleteEvent()
        {
            long? id = Ui.SelectedId(_eventsGrid, "event_id");
            if (!id.HasValue) return;
            string name = Ui.CellText(_eventsGrid.CurrentRow, "name");
            if (!Ui.Confirm(this, "Удалить вид программы «" + name + "»?\n\nБудут удалены заявки и результаты.")) return;
            try { Db.Execute("DELETE FROM events WHERE event_id=?", id.Value); ReloadEvents(null); }
            catch (DbException ex) { MessageBox.Show(this, Ui.Friendly(ex), "Не удалось удалить", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
