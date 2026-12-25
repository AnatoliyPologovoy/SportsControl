using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class MainForm : Form
    {
        private readonly Db _db;
        private readonly Panel _contentPanel;
        private readonly Dictionary<string, BasePage> _pages = new Dictionary<string, BasePage>();
        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private string _currentKey;

        public MainForm(Db db) : this(db, "overview") { }

        public MainForm(Db db, string startPage)
        {
            _db = db;
            Text = "Спортивный учёт — соревнования, участники и результаты";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1560, 900);
            MinimumSize = new Size(1200, 720);
            BackColor = Theme.Bg;
            Font = Theme.Font(9.5F, false);
            AutoScaleMode = AutoScaleMode.Font;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 2;
            shell.RowCount = 1;
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 282f));
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            shell.BackColor = Theme.Bg;
            shell.Margin = new Padding(0);
            shell.Padding = new Padding(0);
            shell.Controls.Add(BuildSidebar(), 0, 0);
            _contentPanel = new Panel();
            _contentPanel.Dock = DockStyle.Fill;
            _contentPanel.BackColor = Theme.Bg;
            shell.Controls.Add(_contentPanel, 1, 0);
            Controls.Add(shell);

            _pages["overview"] = new OverviewPage(db);
            _pages["competitions"] = new CompetitionsPage(db);
            _pages["participants"] = new ParticipantsPage(db);
            _pages["results"] = new ResultsPage(db);
            _pages["reports"] = new ReportsPage(db);
            _pages["reference"] = new ReferencePage(db);
            _pages["help"] = new HelpPage(db);
            foreach (BasePage page in _pages.Values)
            {
                page.Dock = DockStyle.Fill;
                page.Visible = false;
                _contentPanel.Controls.Add(page);
            }
            FormClosing += delegate { _db.Dispose(); };
            ShowPage(String.IsNullOrEmpty(startPage) ? "overview" : startPage);
        }

        private Panel BuildSidebar()
        {
            Panel side = new Panel();
            side.Dock = DockStyle.Fill;
            side.BackColor = Theme.Sidebar;
            side.Margin = new Padding(0);

            Panel brand = new Panel();
            brand.Dock = DockStyle.Top;
            brand.Height = 260;
            brand.BackColor = Theme.Sidebar;
            Panel strip = new Panel();
            strip.Dock = DockStyle.Top;
            strip.Height = 4;
            strip.BackColor = Theme.Accent;
            brand.Controls.Add(strip);
            Label title1 = new Label();
            title1.AutoSize = false;
            title1.Location = new Point(22, 32);
            title1.Size = new Size(250, 64);
            title1.Font = Theme.Semibold(20F);
            title1.ForeColor = Color.White;
            title1.Text = "СПОРТ";
            Label title2 = new Label();
            title2.AutoSize = false;
            title2.Location = new Point(21, 98);
            title2.Size = new Size(250, 76);
            title2.Font = Theme.Semibold(26F);
            title2.ForeColor = Color.FromArgb(134, 214, 207);
            title2.Text = "УЧЁТ";
            Label subtitle = new Label();
            subtitle.AutoSize = false;
            subtitle.Location = new Point(23, 180);
            subtitle.Size = new Size(250, 64);
            subtitle.Font = Theme.Font(8F, false);
            subtitle.ForeColor = Color.FromArgb(169, 190, 206);
            subtitle.Text = "учёт соревнований\nи результатов";
            brand.Controls.Add(title1); brand.Controls.Add(title2); brand.Controls.Add(subtitle);

            Panel nav = new Panel();
            nav.Dock = DockStyle.Fill;
            nav.BackColor = Theme.Sidebar;
            nav.Padding = new Padding(11, 4, 11, 0);
            AddNav(nav, "overview", "01", "Обзор");
            AddNav(nav, "competitions", "02", "Соревнования");
            AddNav(nav, "participants", "03", "Участники");
            AddNav(nav, "results", "04", "Результаты");
            AddNav(nav, "reports", "05", "Отчёты");
            AddNav(nav, "reference", "06", "Справочники");
            AddNav(nav, "help", "07", "Справка");

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 124;
            footer.BackColor = Theme.Sidebar;
            Label course = new Label();
            course.AutoSize = true;
            course.Location = new Point(23, 14);
            course.ForeColor = Color.FromArgb(198, 215, 230);
            course.Font = Theme.Font(9F, false);
            course.Text = "Курсовая работа";
            Label author = new Label();
            author.AutoSize = true;
            author.Location = new Point(23, 44);
            author.ForeColor = Color.FromArgb(143, 169, 191);
            author.Font = Theme.Font(8F, false);
            author.Text = "А.А. Пологовой\nФТФ-2024-ЗО-ИВТ";
            footer.Controls.Add(course); footer.Controls.Add(author);

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = 20;
            spacer.BackColor = Theme.Sidebar;

            side.Controls.Add(nav);
            side.Controls.Add(spacer);
            side.Controls.Add(brand);
            side.Controls.Add(footer);
            return side;
        }

        private void AddNav(Panel nav, string key, string number, string title)
        {
            Button button = new Button();
            button.Text = "  " + number + "  " + title;
            button.AutoSize = false;
            button.Height = 42;
            button.Width = 256;
            button.Location = new Point(13, 12 + (nav.Controls.Count * 46));
            button.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
            button.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
            button.BackColor = Theme.Sidebar;
            button.ForeColor = Color.FromArgb(209, 223, 235);
            button.Font = Theme.Font(9.5F, false);
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(10, 0, 0, 0);
            button.Cursor = Cursors.Hand;
            button.Click += delegate { ShowPage(key); };
            nav.Controls.Add(button);
            _navButtons[key] = button;
        }

        public void ShowPage(string key)
        {
            if (!_pages.ContainsKey(key)) return;
            _currentKey = key;
            foreach (KeyValuePair<string, BasePage> item in _pages)
            {
                bool active = item.Key == key;
                item.Value.Visible = active;
                if (active)
                {
                    try { item.Value.ReloadData(); }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, ex.Message, "Ошибка загрузки данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    item.Value.BringToFront();
                }
            }
            foreach (KeyValuePair<string, Button> item in _navButtons)
            {
                bool active = item.Key == key;
                item.Value.BackColor = active ? Theme.SidebarActive : Theme.Sidebar;
                item.Value.ForeColor = active ? Color.White : Color.FromArgb(209, 223, 235);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5)
            {
                ShowPage(_currentKey);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
