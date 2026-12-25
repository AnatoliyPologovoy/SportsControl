using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class OverviewPage : BasePage
    {
        private readonly Dictionary<string, Label> _metrics = new Dictionary<string, Label>();
        private DataGridView _upcomingGrid;
        private DataGridView _latestGrid;

        public OverviewPage(Db db) : base(db, "Сводка по учёту",
            "Календарь, участники, команды и результаты в одном окне") { }

        public override void ReloadData()
        {
            if (_upcomingGrid == null) BuildUi();
            _metrics["competitions"].Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM competitions"));
            _metrics["events"].Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM events"));
            _metrics["athletes"].Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM athletes"));
            _metrics["teams"].Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM teams"));
            _metrics["results"].Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM results WHERE status='Засчитан'"));

            DataTable upcoming = Db.Query(
                "SELECT strftime('%d.%m.%Y', program_date) AS \"Дата\", start_time AS \"Время\", " +
                "competition_title AS \"Соревнование\", discipline_name AS \"Вид программы\", status AS \"Статус\" " +
                "FROM v_event_schedule WHERE status IN ('Запланирован','Открыт для заявок') " +
                "ORDER BY program_date, start_time, event_id LIMIT 20");
            Ui.BindGrid(_upcomingGrid, upcoming);
            _upcomingGrid.Columns["Дата"].FillWeight = 14;
            _upcomingGrid.Columns["Время"].FillWeight = 10;
            _upcomingGrid.Columns["Соревнование"].FillWeight = 38;
            _upcomingGrid.Columns["Вид программы"].FillWeight = 28;
            _upcomingGrid.Columns["Статус"].FillWeight = 18;

            DataTable source = Db.Query(
                "SELECT program_date, athlete_name, discipline_name, result_value, result_type, result_unit " +
                "FROM v_event_protocol WHERE place=1 AND result_status='Засчитан' " +
                "ORDER BY program_date DESC, result_id DESC LIMIT 20");
            DataTable latest = new DataTable();
            latest.Columns.Add("Дата");
            latest.Columns.Add("Спортсмен");
            latest.Columns.Add("Дисциплина");
            latest.Columns.Add("Результат");
            foreach (DataRow row in source.Rows)
                latest.Rows.Add(InputRules.DateText(row["program_date"]), row["athlete_name"],
                    row["discipline_name"], InputRules.FormatResult(row["result_value"], Convert.ToString(row["result_type"]), Convert.ToString(row["result_unit"])));
            Ui.BindGrid(_latestGrid, latest);
            _latestGrid.Columns["Дата"].FillWeight = 14;
            _latestGrid.Columns["Спортсмен"].FillWeight = 30;
            _latestGrid.Columns["Дисциплина"].FillWeight = 36;
            _latestGrid.Columns["Результат"].FillWeight = 18;
        }

        private void BuildUi()
        {
            TableLayoutPanel body = new TableLayoutPanel();
            body.Dock = DockStyle.Fill;
            body.ColumnCount = 1;
            body.RowCount = 3;
            body.BackColor = Theme.Bg;
            body.Margin = new Padding(0);
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 160f));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 44f));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 56f));

            TableLayoutPanel metrics = new TableLayoutPanel();
            metrics.Dock = DockStyle.Fill;
            metrics.ColumnCount = 5;
            metrics.RowCount = 1;
            metrics.BackColor = Theme.Bg;
            metrics.Margin = new Padding(0, 0, 0, 8);
            for (int i = 0; i < 5; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            string[] keys = new string[] { "competitions", "events", "athletes", "teams", "results" };
            string[] labels = new string[] { "Соревнований", "Видов программы", "Спортсменов", "Команд", "Зачётных итогов" };
            Color[] colors = new Color[] { Theme.Blue, Theme.Accent, Theme.Success, Theme.Warm, Color.FromArgb(93, 78, 124) };
            for (int i = 0; i < keys.Length; i++)
            {
                Label value;
                CardPanel card = MakeMetricCard(labels[i], colors[i], out value);
                card.Margin = new Padding(i == 0 ? 0 : 4, 0, i == 4 ? 0 : 4, 0);
                metrics.Controls.Add(card, i, 0);
                _metrics[keys[i]] = value;
            }
            body.Controls.Add(metrics, 0, 0);

            _upcomingGrid = Ui.CreateGrid();
            CardPanel upcomingCard = Ui.Card("Ближайшие старты", _upcomingGrid);
            upcomingCard.Margin = new Padding(0, 0, 0, 8);
            body.Controls.Add(upcomingCard, 0, 1);

            _latestGrid = Ui.CreateGrid();
            CardPanel latestCard = Ui.Card("Последние победители", _latestGrid);
            latestCard.Margin = new Padding(0);
            body.Controls.Add(latestCard, 0, 2);
            Content.Controls.Add(body);
        }

        private CardPanel MakeMetricCard(string title, Color accent, out Label valueLabel)
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(0);
            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 1;
            table.RowCount = 3;
            table.BackColor = Theme.Card;
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 4f));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            Panel strip = new Panel();
            strip.Dock = DockStyle.Fill;
            strip.BackColor = accent;
            table.Controls.Add(strip, 0, 0);
            Label label = new Label();
            label.Dock = DockStyle.Fill;
            label.Font = Theme.Font(9F, false);
            label.ForeColor = Theme.Muted;
            label.Text = title;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Padding = new Padding(12, 0, 6, 0);
            table.Controls.Add(label, 0, 1);
            valueLabel = new Label();
            valueLabel.Dock = DockStyle.Fill;
            valueLabel.Font = Theme.Semibold(25F);
            valueLabel.ForeColor = Theme.Text;
            valueLabel.Padding = new Padding(12, 0, 6, 0);
            valueLabel.Text = "0";
            valueLabel.TextAlign = ContentAlignment.MiddleLeft;
            table.Controls.Add(valueLabel, 0, 2);
            card.Controls.Add(table);
            return card;
        }
    }
}
