using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class ReportsPage : BasePage
    {
        private ComboBox _reportCombo;
        private ComboBox _filterCombo;
        private Label _filterLabel;
        private Label _reportTitle;
        private Label _reportSubtitle;
        private DataGridView _grid;
        private ReportData _current;
        private bool _loading;

        public ReportsPage(Db db) : base(db, "Отчётность",
            "Готовые выборки, печатные формы и экспорт результатов в CSV и HTML") { }

        public override void ReloadData()
        {
            if (_reportCombo == null) BuildUi();
            string keepReport = _reportCombo.SelectedItem is ReportInfo ? ((ReportInfo)_reportCombo.SelectedItem).Key : "summary";
            _loading = true;
            _reportCombo.DataSource = null;
            _reportCombo.DataSource = ReportService.Reports;
            _reportCombo.DisplayMember = "Title";
            _reportCombo.ValueMember = "Key";
            for (int i = 0; i < _reportCombo.Items.Count; i++)
            {
                ReportInfo info = _reportCombo.Items[i] as ReportInfo;
                if (info != null && info.Key == keepReport) { _reportCombo.SelectedIndex = i; break; }
            }
            if (_reportCombo.SelectedIndex < 0) _reportCombo.SelectedIndex = 0;
            _loading = false;
            LoadFilterAndBuild();
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.BackColor = Theme.Bg;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            CardPanel filterCard = new CardPanel();
            filterCard.Dock = DockStyle.Fill;
            filterCard.Padding = new Padding(12, 6, 12, 6);
            FlowLayoutPanel row = new FlowLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.WrapContents = false;
            row.BackColor = Theme.Card;
            Label reportLabel = new Label();
            reportLabel.Text = "Отчёт"; reportLabel.AutoSize = true; reportLabel.ForeColor = Theme.Muted;
            reportLabel.Margin = new Padding(0, 9, 8, 0); reportLabel.Font = Theme.Font(9F, false);
            _reportCombo = new ComboBox();
            _reportCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _reportCombo.Width = 350; _reportCombo.Font = Theme.Font(9.5F, false);
            _reportCombo.Margin = new Padding(0, 3, 15, 0);
            _reportCombo.SelectedIndexChanged += delegate { if (!_loading) LoadFilterAndBuild(); };
            _filterLabel = new Label();
            _filterLabel.Text = "Фильтр"; _filterLabel.AutoSize = true; _filterLabel.ForeColor = Theme.Muted;
            _filterLabel.Margin = new Padding(0, 9, 8, 0); _filterLabel.Font = Theme.Font(9F, false);
            _filterCombo = new ComboBox();
            _filterCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _filterCombo.Width = 400; _filterCombo.Font = Theme.Font(9.5F, false);
            _filterCombo.Margin = new Padding(0, 3, 12, 0);
            _filterCombo.SelectedIndexChanged += delegate { if (!_loading) BuildCurrent(); };
            Button build = Ui.PrimaryButton("Построить");
            build.Click += delegate { BuildCurrent(); };
            build.Margin = new Padding(0, 2, 7, 0);
            row.Controls.Add(reportLabel); row.Controls.Add(_reportCombo); row.Controls.Add(_filterLabel);
            row.Controls.Add(_filterCombo); row.Controls.Add(build);
            filterCard.Controls.Add(row);
            root.Controls.Add(filterCard, 0, 0);

            _reportTitle = new Label();
            _reportTitle.Dock = DockStyle.Fill;
            _reportTitle.AutoSize = false;
            _reportTitle.Font = Theme.Semibold(14F);
            _reportTitle.ForeColor = Theme.Text;
            _reportTitle.TextAlign = ContentAlignment.BottomLeft;
            _reportTitle.Padding = new Padding(2, 0, 0, 0);
            root.Controls.Add(_reportTitle, 0, 1);

            Panel actionHost = new Panel();
            actionHost.Dock = DockStyle.Fill;
            actionHost.BackColor = Theme.Bg;
            _reportSubtitle = new Label();
            _reportSubtitle.Dock = DockStyle.Fill;
            _reportSubtitle.AutoSize = false;
            _reportSubtitle.ForeColor = Theme.Muted;
            _reportSubtitle.Font = Theme.Font(9F, false);
            _reportSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            Button csv = Ui.ToolButton("Экспорт CSV");
            Button html = Ui.ToolButton("Открыть HTML");
            csv.Click += delegate { ExportCsv(); };
            html.Click += delegate { ExportHtml(); };
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Right;
            actions.AutoSize = true;
            actions.BackColor = Theme.Bg;
            actions.WrapContents = false;
            actions.Controls.Add(html); actions.Controls.Add(csv);
            actionHost.Controls.Add(_reportSubtitle);
            actionHost.Controls.Add(actions);
            root.Controls.Add(actionHost, 0, 2);

            _grid = Ui.CreateGrid();
            CardPanel card = Ui.Card("Предпросмотр отчёта", _grid);
            card.Margin = new Padding(0);
            root.Controls.Add(card, 0, 3);
            Content.Controls.Add(root);
        }

        private ReportInfo CurrentInfo()
        {
            ReportInfo info = _reportCombo.SelectedItem as ReportInfo;
            if (info == null) info = ReportService.Reports[1];
            return info;
        }

        private long? FilterValue()
        {
            Choice c = _filterCombo.SelectedItem as Choice;
            return c == null ? (long?)null : Convert.ToInt64(c.Value);
        }

        private void LoadFilterAndBuild()
        {
            ReportInfo info = CurrentInfo();
            List<Choice> options = String.IsNullOrEmpty(info.FilterKind) ? new List<Choice>() : ReportService.FilterOptions(Db, info.FilterKind);
            _loading = true;
            try
            {
                _filterLabel.Text = info.FilterKind == "competition" ? "Соревнование" : info.FilterKind == "discipline" ? "Дисциплина" : "Фильтр";
                _filterCombo.Enabled = options.Count > 0;
                if (options.Count > 0)
                {
                    _filterCombo.DataSource = null;
                    _filterCombo.DataSource = options;
                    _filterCombo.DisplayMember = "Text";
                    _filterCombo.ValueMember = "Value";
                    _filterCombo.SelectedIndex = 0;
                }
                else
                {
                    _filterCombo.DataSource = null;
                    _filterCombo.Items.Clear();
                    _filterCombo.Items.Add("Все данные");
                    _filterCombo.SelectedIndex = 0;
                }
            }
            finally { _loading = false; }
            BuildCurrent();
        }

        private void BuildCurrent()
        {
            ReportInfo info = CurrentInfo();
            _current = ReportService.Build(Db, info.Key, FilterValue());
            _reportTitle.Text = _current.Title;
            _reportSubtitle.Text = _current.Subtitle + "  ·  строк: " + _current.Table.Rows.Count;
            Ui.BindGrid(_grid, _current.Table);
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            ApplyWeights(info.Key);
        }

        private void ApplyWeights(string key)
        {
            if (key == "summary") { W("Соревнование", 260); W("Период", 150); W("Город", 90); W("Видов", 60); }
            else if (key == "standings") { W("Команда", 260); W("Очки", 70); }
            else if (key == "athlete_stats") W("Спортсмен", 240);
            else if (key == "schedule") { W("Соревнование", 210); W("Вид программы", 220); }
            else if (key == "coach_load") W("Тренер", 240);
            else if (key == "best_results") { W("Соревнование", 170); W("Спортсмен", 190); W("Команда", 170); }
            else if (key == "without_result") { W("Соревнование", 180); W("Вид программы", 190); W("Спортсмен", 170); }
            else if (key == "awards") { W("Награда", 160); W("Спортсмен", 170); W("Команда", 150); }
        }

        private void W(string column, float weight)
        {
            if (_grid.Columns[column] != null) _grid.Columns[column].FillWeight = weight;
        }

        private void ExportCsv()
        {
            if (_current == null) return;
            try
            {
                string path = ReportService.ExportCsv(_current);
                MessageBox.Show(this, "Файл сохранён:\n" + path, "Экспорт CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Экспорт CSV", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ExportHtml()
        {
            if (_current == null) return;
            try
            {
                string path = ReportService.ExportHtml(_current);
                try { Process.Start(path); } catch { }
                MessageBox.Show(this, "Отчёт сохранён и открыт:\n" + path, "Экспорт HTML", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Экспорт HTML", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
