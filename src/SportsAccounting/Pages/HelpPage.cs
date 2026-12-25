using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class HelpPage : BasePage
    {
        private Label _dbInfo;
        private RichTextBox _guide;

        public HelpPage(Db db) : base(db, "Справка и обслуживание",
            "Краткое руководство, сведения о целостности данных и резервная копия базы") { }

        public override void ReloadData()
        {
            if (_guide == null) BuildUi();
            RefreshInfo();
        }

        private void BuildUi()
        {
            TableLayoutPanel split = new TableLayoutPanel();
            split.Dock = DockStyle.Fill;
            split.ColumnCount = 2;
            split.RowCount = 1;
            split.BackColor = Theme.Bg;
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));

            _guide = new RichTextBox();
            _guide.Dock = DockStyle.Fill;
            _guide.BorderStyle = BorderStyle.None;
            _guide.ReadOnly = true;
            _guide.BackColor = Theme.Card;
            _guide.ForeColor = Theme.Text;
            _guide.Font = Theme.Font(9.5F, false);
            _guide.Text = "НАЗНАЧЕНИЕ\r\n" +
                "Приложение ведёт учёт видов спорта, организаций, команд, спортсменов, тренеров, соревнований, " +
                "видов программы, заявок, результатов и наград.\r\n\r\n" +
                "РЕКОМЕНДУЕМЫЙ ПОРЯДОК РАБОТЫ\r\n" +
                "1. Справочники. Заполните виды спорта, дисциплины и организации. Для дисциплины укажите тип " +
                "результата: «Время» (меньше — лучше) или «Количественный результат» (больше — лучше).\r\n" +
                "2. Участники. Добавьте спортсменов, команды и тренеров. Кнопками «Состав» и «Тренеры» " +
                "оформите периоды членства и назначений.\r\n" +
                "3. Соревнования. Создайте соревнование, затем его виды программы. Дата вида программы должна " +
                "входить в период соревнования.\r\n" +
                "4. Результаты. Выберите соревнование и вид программы, добавьте заявку, введите результат. " +
                "Место и протокол формируются автоматически; награды вносятся отдельно.\r\n" +
                "5. Отчётность. Постройте готовую выборку, сохраните её в CSV или HTML.\r\n\r\n" +
                "ПРОВЕРКИ БАЗЫ ДАННЫХ\r\n" +
                "• внешние ключи включены при каждом соединении;\r\n" +
                "• команда, вид спорта и пол должны соответствовать виду программы;\r\n" +
                "• спортсмен должен состоять в команде на дату старта;\r\n" +
                "• периоды членства в командах не пересекаются;\r\n" +
                "• по заявке допускается один результат;\r\n" +
                "• штрафные очки допустимы только для дисциплин с единицей «оч.»;\r\n" +
                "• нельзя снять заявку после внесения результата.\r\n\r\n" +
                "ГОРЯЧИЕ КЛАВИШИ\r\n" +
                "F5 — обновить данные текущей страницы; Esc — закрыть диалоговое окно.\r\n\r\n" +
                "ПРИМЕЧАНИЕ\r\n" +
                "Демонстрационные фамилии, организации и результаты вымышлены. " +
                "Перед реальной эксплуатацией замените их и при необходимости добавьте авторизацию.";
            CardPanel guideCard = Ui.Card("Порядок работы", _guide);
            guideCard.Margin = new Padding(0, 0, 7, 0);
            split.Controls.Add(guideCard, 0, 0);

            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Theme.Card;
            TableLayoutPanel rightLayout = new TableLayoutPanel();
            rightLayout.Dock = DockStyle.Fill;
            rightLayout.ColumnCount = 1;
            rightLayout.RowCount = 4;
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            Label title = new Label();
            title.Text = "СОСТОЯНИЕ БАЗЫ"; title.Font = Theme.Semibold(10F); title.ForeColor = Theme.Text;
            title.Dock = DockStyle.Fill; title.TextAlign = ContentAlignment.MiddleLeft;
            rightLayout.Controls.Add(title, 0, 0);
            _dbInfo = new Label();
            _dbInfo.AutoSize = true;
            _dbInfo.MaximumSize = new Size(370, 0);
            _dbInfo.Font = Theme.Font(9.2F, false); _dbInfo.ForeColor = Theme.Text;
            _dbInfo.Margin = new Padding(0, 5, 0, 8);
            rightLayout.Controls.Add(_dbInfo, 0, 1);

            Panel buttons = new Panel();
            buttons.Dock = DockStyle.Fill;
            buttons.AutoSize = true;
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Top; flow.AutoSize = true; flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false; flow.BackColor = Theme.Card;
            Button backup = Ui.PrimaryButton("Создать резервную копию");
            Button integrity = Ui.SecondaryButton("Проверить целостность");
            backup.Click += delegate { Backup(); };
            integrity.Click += delegate { CheckIntegrity(); };
            flow.Controls.Add(backup); flow.Controls.Add(integrity);
            buttons.Controls.Add(flow);
            rightLayout.Controls.Add(buttons, 0, 2);

            Label about = new Label();
            about.AutoSize = true; about.MaximumSize = new Size(370, 0);
            about.ForeColor = Theme.Muted; about.Font = Theme.Font(9F, false);
            about.Text = "Приложение «Спортивный учёт», версия 1.2\r\nC# WinForms · .NET Framework 4.8 · SQLite\r\nКурсовая работа по дисциплине «Базы данных»";
            about.Margin = new Padding(0, 24, 0, 0);
            rightLayout.Controls.Add(about, 0, 3);
            right.Controls.Add(rightLayout);
            CardPanel rightCard = Ui.Card("Надёжность данных", right);
            rightCard.Margin = new Padding(7, 0, 0, 0);
            split.Controls.Add(rightCard, 1, 0);
            Content.Controls.Add(split);
        }

        private void RefreshInfo()
        {
            string integrity = Db.IntegrityCheck();
            int fk = Db.ForeignKeyErrorCount();
            FileInfo file = new FileInfo(Db.DatabasePath);
            _dbInfo.Text = "Файл: " + file.Name + "\r\nРазмер: " + (file.Length / 1024.0).ToString("0.0") + " КБ\r\n" +
                "Проверка целостности: " + integrity + "\r\nНарушений внешних ключей: " + fk + "\r\n\r\n" +
                "Записей: соревнований — " + Db.Scalar("SELECT COUNT(*) FROM competitions") +
                ", спортсменов — " + Db.Scalar("SELECT COUNT(*) FROM athletes") +
                ", заявок — " + Db.Scalar("SELECT COUNT(*) FROM entries") +
                ", результатов — " + Db.Scalar("SELECT COUNT(*) FROM results") + ".";
        }

        private void CheckIntegrity()
        {
            RefreshInfo();
            if (Db.IntegrityCheck() == "ok" && Db.ForeignKeyErrorCount() == 0)
                MessageBox.Show(this, "Проверка SQLite: ok.\nНарушений внешних ключей не найдено.", "Проверка целостности", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                MessageBox.Show(this, "Обнаружены ошибки целостности. Создайте резервную копию и проверьте базу.", "Проверка целостности", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void Backup()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Сохранить резервную копию";
                dialog.Filter = "SQLite database (*.db)|*.db|Все файлы (*.*)|*.*";
                dialog.FileName = "sports_accounting_backup_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".db";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Db.Backup(dialog.FileName);
                    MessageBox.Show(this, "Копия сохранена:\n" + dialog.FileName, "Резервная копия", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Резервная копия", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
