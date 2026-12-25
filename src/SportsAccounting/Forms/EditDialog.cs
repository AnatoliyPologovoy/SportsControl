using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SportsAccounting
{
    public enum FieldKind { Text, Combo, Date, Int, Float, Check, Memo }

    public class FieldSpec
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public FieldKind Kind { get; set; }
        public bool Required { get; set; }
        public List<Choice> Choices { get; set; }
        public string Hint { get; set; }
        public bool ZeroIsNull { get; set; }

        public static FieldSpec Text(string key, string label, bool required)
        {
            return new FieldSpec { Key = key, Label = label, Kind = FieldKind.Text, Required = required };
        }

        public static FieldSpec Memo(string key, string label)
        {
            return new FieldSpec { Key = key, Label = label, Kind = FieldKind.Memo, Required = false };
        }

        public static FieldSpec Date(string key, string label, bool required)
        {
            return new FieldSpec { Key = key, Label = label, Kind = FieldKind.Date, Required = required };
        }

        public static FieldSpec Combo(string key, string label, bool required, List<Choice> choices)
        {
            return new FieldSpec { Key = key, Label = label, Kind = FieldKind.Combo, Required = required, Choices = choices };
        }

        public static FieldSpec Int(string key, string label, bool required)
        {
            return new FieldSpec { Key = key, Label = label, Kind = FieldKind.Int, Required = required };
        }

        public static FieldSpec Float(string key, string label, bool required)
        {
            return new FieldSpec { Key = key, Label = label, Kind = FieldKind.Float, Required = required };
        }

        public static FieldSpec Check(string key, string label)
        {
            return new FieldSpec { Key = key, Label = label, Kind = FieldKind.Check, Required = false };
        }
    }

    /// <summary>Универсальная экранная форма ввода атрибутов сущности.</summary>
    public class EditDialog : Form
    {
        private readonly List<FieldSpec> _fields;
        private readonly Dictionary<string, Control> _controls = new Dictionary<string, Control>();
        private readonly ToolTip _tips = new ToolTip();
        private readonly Func<Dictionary<string, object>, string> _validator;
        public Dictionary<string, object> Values { get; private set; }

        public EditDialog(string title, string intro, List<FieldSpec> fields,
                          Dictionary<string, object> initial,
                          Func<Dictionary<string, object>, string> validator)
        {
            _fields = fields;
            _validator = validator;
            Text = title;
            Font = Theme.Font(9.5F, false);
            BackColor = Color.White;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(900, Math.Min(880, 170 + fields.Count * 52 + (fields.Count > 6 ? 80 : 0)));

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80f));
            root.BackColor = Color.White;

            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = Color.FromArgb(23, 59, 93);
            Label titleLabel = new Label();
            titleLabel.AutoSize = false;
            titleLabel.Location = new Point(22, 12);
            titleLabel.Size = new Size(850, 52);
            titleLabel.Font = Theme.Semibold(14F);
            titleLabel.ForeColor = Color.White;
            titleLabel.Text = title;
            header.Controls.Add(titleLabel);
            if (!String.IsNullOrEmpty(intro))
            {
                Label introLabel = new Label();
                introLabel.AutoSize = false;
                introLabel.Location = new Point(23, 64);
                introLabel.Size = new Size(850, 36);
                introLabel.ForeColor = Color.FromArgb(201, 220, 235);
                introLabel.Font = Theme.Font(9F, false);
                introLabel.Text = intro;
                header.Controls.Add(introLabel);
            }
            root.Controls.Add(header, 0, 0);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.AutoScroll = true;
            body.Padding = new Padding(22, 14, 22, 6);
            TableLayoutPanel form = new TableLayoutPanel();
            form.Dock = DockStyle.Top;
            form.AutoSize = true;
            form.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            form.ColumnCount = 2;
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310F));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            form.BackColor = Color.White;
            int row = 0;
            foreach (FieldSpec field in fields)
            {
                Label label = new Label();
                label.Text = field.Label + (field.Required ? " *" : "");
                label.Font = Theme.Font(9.5F, false);
                label.ForeColor = Theme.Text;
                label.TextAlign = ContentAlignment.MiddleLeft;
                label.AutoSize = true;
                label.Anchor = AnchorStyles.Left;
                label.Margin = new Padding(0, 3, 8, 4);
                form.RowStyles.Add(new RowStyle(field.Kind == FieldKind.Memo ? SizeType.Absolute : SizeType.AutoSize));
                form.Controls.Add(label, 0, row);

                Control control = CreateControl(field, initial);
                control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                control.Margin = new Padding(0, 3, 0, 4);
                form.Controls.Add(control, 1, row);
                _controls[field.Key] = control;
                if (field.Kind == FieldKind.Memo) control.Height = 58;
                if (!String.IsNullOrEmpty(field.Hint)) _tips.SetToolTip(control, field.Hint);
                row++;
            }
            body.Controls.Add(form);
            root.Controls.Add(body, 0, 1);

            FlowLayoutPanel footer = new FlowLayoutPanel();
            footer.Dock = DockStyle.Fill;
            footer.FlowDirection = FlowDirection.RightToLeft;
            footer.BackColor = Color.FromArgb(246, 249, 252);
            footer.Padding = new Padding(0, 14, 18, 16);
            Button cancel = Ui.SecondaryButton("Отмена");
            cancel.DialogResult = DialogResult.Cancel;
            Button save = Ui.PrimaryButton("Сохранить");
            save.Click += delegate { SaveAndClose(); };
            footer.Controls.Add(save);
            footer.Controls.Add(cancel);
            root.Controls.Add(footer, 0, 2);
            Controls.Add(root);
            AcceptButton = save;
            CancelButton = cancel;
        }

        private Control CreateControl(FieldSpec field, Dictionary<string, object> initial)
        {
            object value = initial != null && initial.ContainsKey(field.Key) ? initial[field.Key] : null;
            switch (field.Kind)
            {
                case FieldKind.Combo:
                    {
                        ComboBox combo = new ComboBox();
                        combo.DropDownStyle = ComboBoxStyle.DropDownList;
                        combo.FlatStyle = FlatStyle.Flat;
                        combo.Font = Theme.Font(9.5F, false);
                        if (field.Choices != null)
                            for (int k = 0; k < field.Choices.Count; k++) combo.Items.Add(field.Choices[k]);
                        combo.Height = 30;
                        if (value != null)
                        {
                            for (int i = 0; i < field.Choices.Count; i++)
                            {
                                if (Convert.ToString(field.Choices[i].Value) == Convert.ToString(value))
                                {
                                    combo.SelectedIndex = i;
                                    break;
                                }
                            }
                        }
                        if (combo.SelectedIndex < 0 && field.Choices.Count > 0) combo.SelectedIndex = 0;
                        return combo;
                    }
                case FieldKind.Date:
                    {
                        DateTimePicker picker = new DateTimePicker();
                        picker.Format = DateTimePickerFormat.Custom;
                        picker.CustomFormat = "dd.MM.yyyy";
                        picker.Font = Theme.Font(9.5F, false);
                        DateTime? date = InputRules.DateOrNull(value);
                        if (!field.Required)
                        {
                            picker.ShowCheckBox = true;
                            picker.Checked = date.HasValue;
                        }
                        picker.Value = date.HasValue ? date.Value : DateTime.Today;
                        return picker;
                    }
                case FieldKind.Int:
                    {
                        NumericUpDown number = new NumericUpDown();
                        number.Minimum = 0;
                        number.Maximum = 1000000;
                        number.DecimalPlaces = 0;
                        number.ThousandsSeparator = false;
                        number.Font = Theme.Font(9.5F, false);
                        number.Height = 30;
                        if (value != null) number.Value = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                        else number.Value = 0;
                        return number;
                    }
                case FieldKind.Float:
                    {
                        TextBox text = new TextBox();
                        text.Font = Theme.Font(9.5F, false);
                        text.Height = 30;
                        if (value != null) text.Text = Convert.ToString(value, CultureInfo.InvariantCulture).Replace('.', ',');
                        return text;
                    }
                case FieldKind.Check:
                    {
                        CheckBox check = new CheckBox();
                        check.Text = field.Hint ?? "Да";
                        check.Font = Theme.Font(9.5F, false);
                        check.Checked = value != null && value != DBNull.Value && Convert.ToInt32(value) != 0;
                        check.AutoSize = true;
                        return check;
                    }
                case FieldKind.Memo:
                    {
                        TextBox memo = new TextBox();
                        memo.Multiline = true;
                        memo.ScrollBars = ScrollBars.Vertical;
                        memo.Font = Theme.Font(9.5F, false);
                        memo.Text = value == null || value == DBNull.Value ? String.Empty : Convert.ToString(value);
                        return memo;
                    }
                default:
                    {
                        TextBox text = new TextBox();
                        text.Font = Theme.Font(9.5F, false);
                        text.Height = 30;
                        text.Text = value == null || value == DBNull.Value ? String.Empty : Convert.ToString(value);
                        return text;
                    }
            }
        }

        private void SaveAndClose()
        {
            try
            {
                Dictionary<string, object> result = new Dictionary<string, object>();
                foreach (FieldSpec field in _fields)
                {
                    Control control = _controls[field.Key];
                    object value = null;
                    switch (field.Kind)
                    {
                        case FieldKind.Combo:
                            {
                                ComboBox combo = (ComboBox)control;
                                if (combo.SelectedItem == null)
                                {
                                    if (field.Required) Fail("Выберите значение поля «" + field.Label + "».");
                                    value = null;
                                }
                                else
                                    value = ((Choice)combo.SelectedItem).Value;
                                break;
                            }
                        case FieldKind.Date:
                            {
                                DateTimePicker picker = (DateTimePicker)control;
                                if (picker.ShowCheckBox && !picker.Checked) value = null;
                                else value = picker.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                                break;
                            }
                        case FieldKind.Int:
                            {
                                decimal number = ((NumericUpDown)control).Value;
                                if (!field.Required && (number == 0 || field.ZeroIsNull)) value = null;
                                else value = (long)number;
                                break;
                            }
                        case FieldKind.Float:
                            {
                                string text = ((TextBox)control).Text.Trim().Replace(',', '.');
                                if (text.Length == 0) value = null;
                                else
                                {
                                    double number;
                                    if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                                        Fail("Поле «" + field.Label + "» должно быть числом.");
                                    value = number;
                                }
                                break;
                            }
                        case FieldKind.Check:
                            value = ((CheckBox)control).Checked ? 1L : 0L;
                            break;
                        default:
                            {
                                string text = ((TextBox)control).Text.Trim();
                                value = text.Length == 0 ? null : text;
                                break;
                            }
                    }
                    if (field.Required && (value == null || (value is string && ((string)value).Length == 0)))
                        Fail("Заполните поле «" + field.Label + "».");
                    result[field.Key] = value;
                }
                if (_validator != null)
                {
                    string message = _validator(result);
                    if (!String.IsNullOrEmpty(message)) Fail(message);
                }
                Values = result;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (InputException) { }
        }

        private void Fail(string message)
        {
            MessageBox.Show(this, message, "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            throw new InputException();
        }

        private class InputException : Exception { }

        public static Dictionary<string, object> RowDictionary(System.Data.DataRow row)
        {
            Dictionary<string, object> values = new Dictionary<string, object>();
            if (row == null) return values;
            foreach (System.Data.DataColumn column in row.Table.Columns)
                values[column.ColumnName] = row[column] == DBNull.Value ? null : row[column];
            return values;
        }
    }
}
