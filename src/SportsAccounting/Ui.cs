using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    /// <summary>Общие элементы интерфейса: карточки, таблицы, панели заголовков, кнопки.</summary>
    public static class Ui
    {
        public static Panel PageHeader(string title, string subtitle)
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 100;
            header.BackColor = Theme.Bg;
            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 1;
            table.RowCount = 2;
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 60f));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            table.Margin = new Padding(0);
            table.Padding = new Padding(0);
            Label titleLabel = new Label();
            titleLabel.Dock = DockStyle.Fill;
            titleLabel.Font = Theme.Semibold(19F);
            titleLabel.ForeColor = Theme.Text;
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            titleLabel.Text = title;
            Label subLabel = new Label();
            subLabel.Dock = DockStyle.Fill;
            subLabel.Font = Theme.Font(9.2F, false);
            subLabel.ForeColor = Theme.Muted;
            subLabel.TextAlign = ContentAlignment.TopLeft;
            subLabel.Text = subtitle;
            table.Controls.Add(titleLabel, 0, 0);
            table.Controls.Add(subLabel, 0, 1);
            header.Controls.Add(table);
            return header;
        }

        public static Panel DialogHeader(string title, string subtitle)
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = Color.FromArgb(23, 59, 93);
            Label titleLabel = new Label();
            titleLabel.AutoSize = false;
            titleLabel.Location = new Point(22, 12);
            titleLabel.Size = new Size(1000, 52);
            titleLabel.Font = Theme.Semibold(14F);
            titleLabel.ForeColor = Color.White;
            titleLabel.Text = title;
            header.Controls.Add(titleLabel);
            Label subLabel = new Label();
            subLabel.AutoSize = false;
            subLabel.Location = new Point(23, 63);
            subLabel.Size = new Size(1000, 34);
            subLabel.Font = Theme.Font(9.5F, false);
            subLabel.ForeColor = Color.FromArgb(201, 220, 235);
            subLabel.Text = subtitle;
            header.Controls.Add(subLabel);
            return header;
        }

        public static Button MakeButton(string text, Color backColor, Color foreColor, Font font, int minWidth)
        {
            Button button = new Button();
            button.Text = text;
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.MinimumSize = new Size(minWidth, 34);
            button.Height = 34;
            button.Padding = new Padding(16, 2, 16, 2);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(backColor, 0.08f);
            button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(backColor, 0.15f);
            button.BackColor = backColor;
            button.ForeColor = foreColor;
            button.Font = font;
            button.Cursor = Cursors.Hand;
            button.Margin = new Padding(0, 0, 7, 0);
            button.UseVisualStyleBackColor = false;
            return button;
        }

        public static Button PrimaryButton(string text)
        {
            return MakeButton(text, Theme.Accent, Color.White, Theme.Semibold(9F), 92);
        }

        public static Button SecondaryButton(string text)
        {
            return MakeButton(text, Color.FromArgb(234, 241, 247), Theme.Text, Theme.Font(9F, false), 84);
        }

        public static Button ToolButton(string text)
        {
            return MakeButton(text, Color.FromArgb(233, 240, 246), Color.FromArgb(35, 67, 91), Theme.Font(9F, false), 72);
        }

        public static Button DangerButton(string text)
        {
            return MakeButton(text, Theme.DangerSoft, Color.FromArgb(141, 53, 53), Theme.Font(9F, false), 72);
        }

        public static FlowLayoutPanel Toolbar(params Control[] controls)
        {
            FlowLayoutPanel panel = new FlowLayoutPanel();
            panel.Dock = DockStyle.Top;
            panel.AutoSize = true;
            panel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            panel.WrapContents = false;
            panel.BackColor = Theme.Card;
            panel.Padding = new Padding(0, 2, 0, 8);
            panel.Margin = new Padding(0);
            if (controls != null)
            {
                for (int i = 0; i < controls.Length; i++) panel.Controls.Add(controls[i]);
            }
            return panel;
        }

        public static DataGridView CreateGrid()
        {
            DataGridView grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.HeaderRow;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(49, 82, 106);
            grid.ColumnHeadersDefaultCellStyle.Font = Theme.Semibold(9F);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4);
            grid.ColumnHeadersHeight = 40;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.ForeColor = Theme.Text;
            grid.DefaultCellStyle.Font = Theme.Font(9.5F, false);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(205, 231, 228);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(20, 59, 64);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 253);
            grid.RowTemplate.Height = 34;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs e)
            {
                if (e.Value == null || e.Value == DBNull.Value) e.Value = "—";
            };
            return grid;
        }

        public static void BindGrid(DataGridView grid, DataTable table, params string[] hiddenColumns)
        {
            grid.DataSource = null;
            grid.DataSource = table;
            if (hiddenColumns != null)
            {
                for (int i = 0; i < hiddenColumns.Length; i++)
                {
                    string column = hiddenColumns[i];
                    if (grid.Columns[column] != null) grid.Columns[column].Visible = false;
                }
            }
        }

        public static long? SelectedId(DataGridView grid, string column)
        {
            if (grid.CurrentRow == null) return null;
            object value = grid.CurrentRow.Cells[column].Value;
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt64(value);
        }

        public static string CellText(DataGridViewRow row, string column)
        {
            if (row == null) return String.Empty;
            object value = row.Cells[column].Value;
            return value == null || value == DBNull.Value ? String.Empty : Convert.ToString(value);
        }

        public static void SelectRow(DataGridView grid, string column, long id)
        {
            if (grid.Rows.Count == 0) return;
            foreach (DataGridViewRow row in grid.Rows)
            {
                object value = row.Cells[column].Value;
                if (value != null && value != DBNull.Value && Convert.ToInt64(value) == id)
                {
                    grid.ClearSelection();
                    row.Selected = true;
                    foreach (DataGridViewCell cell in row.Cells)
                    {
                        if (cell.OwningColumn.Visible)
                        {
                            grid.CurrentCell = cell;
                            break;
                        }
                    }
                    return;
                }
            }
        }

        public static CardPanel Card(string title, Control body, params Control[] buttons)
        {
            CardPanel panel = new CardPanel();
            panel.Dock = DockStyle.Fill;
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.BackColor = Theme.Card;
            layout.Padding = new Padding(0);
            layout.Margin = new Padding(0);
            int row = 0;
            Label titleLabel = new Label();
            titleLabel.Dock = DockStyle.Fill;
            titleLabel.Font = Theme.Semibold(11F);
            titleLabel.ForeColor = Theme.Text;
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            titleLabel.Text = title;
            layout.RowCount = 2 + (buttons != null && buttons.Length > 0 ? 1 : 0);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            if (buttons != null && buttons.Length > 0)
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.Controls.Add(titleLabel, 0, row++);
            if (buttons != null && buttons.Length > 0)
                layout.Controls.Add(Toolbar(buttons), 0, row++);
            body.Dock = DockStyle.Fill;
            layout.Controls.Add(body, 0, row);
            panel.Controls.Add(layout);
            return panel;
        }

        public static string Friendly(DbException ex)
        {
            string message = ex.Message;
            if (message.Contains("UNIQUE constraint failed"))
                return "Такая запись уже существует. Проверьте уникальные поля.\n\n" + message;
            if (message.Contains("FOREIGN KEY constraint failed"))
                return "Операция нарушает ссылочную целостность: запись используется в связанных таблицах.";
            return message;
        }

        public static bool Confirm(IWin32Window owner, string text)
        {
            return MessageBox.Show(owner, text, "Подтверждение", MessageBoxButtons.YesNo,
                                   MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}
