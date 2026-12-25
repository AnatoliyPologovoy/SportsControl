using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SportsAccounting
{
    public class ResultDialog : Form
    {
        private ComboBox _status;
        private TextBox _value;
        private TextBox _penalty;
        private TextBox _note;
        private readonly string _resultType;
        private readonly string _unit;
        public double? ResultValue { get; private set; }
        public double PenaltyPoints { get; private set; }
        public string ResultStatus { get; private set; }
        public string Note { get; private set; }

        public ResultDialog(string athlete, string discipline, string date, string resultType,
                            string unit, object currentValue, string currentStatus,
                            object currentPenalty, string currentNote)
        {
            _resultType = resultType;
            _unit = unit;
            Text = "Результат выступления";
            Font = Theme.Font(9.5F, false);
            BackColor = Color.White;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            ClientSize = new Size(820, 560);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80f));
            root.Controls.Add(Ui.DialogHeader("Результат выступления", athlete + " · " + discipline + " · " + date), 0, 0);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(22, 14, 22, 5);
            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Top;
            table.AutoSize = true;
            table.ColumnCount = 2;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            int row = 0;

            AddLabel(table, "Статус результата", row);
            _status = new ComboBox();
            _status.DropDownStyle = ComboBoxStyle.DropDownList;
            _status.Font = Theme.Font(9.5F, false);
            _status.Items.AddRange(new object[] { "Засчитан", "Не завершил", "Дисквалифицирован", "Не стартовал" });
            _status.SelectedItem = String.IsNullOrEmpty(currentStatus) ? "Засчитан" : currentStatus;
            _status.Dock = DockStyle.Fill;
            table.Controls.Add(_status, 1, row++);

            AddLabel(table, "Зачётный результат", row);
            _value = new TextBox();
            _value.Font = Theme.Font(9.5F, false);
            _value.Text = currentValue == null || currentValue == DBNull.Value ? String.Empty :
                InputRules.FormatResult(currentValue, resultType, null);
            _value.Dock = DockStyle.Fill;
            table.Controls.Add(_value, 1, row++);

            AddLabel(table, "Штрафные очки", row);
            _penalty = new TextBox();
            _penalty.Font = Theme.Font(9.5F, false);
            _penalty.Text = currentPenalty == null || currentPenalty == DBNull.Value ? "0" :
                Convert.ToDouble(currentPenalty, CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
            _penalty.Dock = DockStyle.Fill;
            _penalty.Enabled = unit == "оч.";
            table.Controls.Add(_penalty, 1, row++);
            if (unit != "оч.")
            {
                _penalty.BackColor = Color.FromArgb(242, 245, 248);
                _penalty.Text = "0";
            }

            AddLabel(table, "Примечание", row);
            _note = new TextBox();
            _note.Multiline = true;
            _note.Height = 70;
            _note.ScrollBars = ScrollBars.Vertical;
            _note.Font = Theme.Font(9.5F, false);
            _note.Text = currentNote ?? String.Empty;
            _note.Dock = DockStyle.Fill;
            table.Controls.Add(_note, 1, row++);

            Label hint = new Label();
            hint.AutoSize = true;
            hint.MaximumSize = new Size(520, 0);
            hint.ForeColor = Theme.Muted;
            hint.Font = Theme.Font(8.8F, false);
            hint.Text = resultType == "TIME"
                ? "Время: ММ:СС,СС или ЧЧ:ММ:СС,СС. Незачтённый результат оставляйте пустым."
                : "Количественный результат в единицах: " + unit + ". Штраф вычитается только в очковых дисциплинах.";
            table.Controls.Add(hint, 0, row);
            table.SetColumnSpan(hint, 2);
            body.Controls.Add(table);
            root.Controls.Add(body, 0, 1);

            FlowLayoutPanel footer = new FlowLayoutPanel();
            footer.Dock = DockStyle.Fill;
            footer.FlowDirection = FlowDirection.RightToLeft;
            footer.BackColor = Color.FromArgb(246, 249, 252);
            footer.Padding = new Padding(0, 14, 18, 16);
            Button cancel = Ui.SecondaryButton("Отмена");
            cancel.DialogResult = DialogResult.Cancel;
            Button save = Ui.PrimaryButton("Сохранить");
            save.Click += delegate { SaveResult(); };
            footer.Controls.Add(save);
            footer.Controls.Add(cancel);
            root.Controls.Add(footer, 0, 2);
            Controls.Add(root);
            AcceptButton = save;
            CancelButton = cancel;
        }

        private void AddLabel(TableLayoutPanel table, string text, int row)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Anchor = AnchorStyles.Left;
            label.Font = Theme.Font(9.5F, false);
            label.ForeColor = Theme.Text;
            label.Margin = new Padding(0, 5, 8, 5);
            table.Controls.Add(label, 0, row);
        }

        private void SaveResult()
        {
            string status = Convert.ToString(_status.SelectedItem);
            double? value = null;
            if (status == "Засчитан")
            {
                try { value = InputRules.ParseResult(_value.Text, _resultType); }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            double penalty = 0;
            if (_unit == "оч.")
            {
                string text = _penalty.Text.Trim().Replace(',', '.');
                if (text.Length > 0 && (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out penalty) || penalty < 0))
                {
                    MessageBox.Show(this, "Штрафные очки должны быть неотрицательным числом.", "Проверка данных",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            ResultStatus = status;
            ResultValue = value;
            PenaltyPoints = penalty;
            Note = _note.Text.Trim();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
