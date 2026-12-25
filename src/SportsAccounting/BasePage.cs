using System.Drawing;
using System.Windows.Forms;

namespace SportsAccounting
{
    public abstract class BasePage : UserControl
    {
        protected readonly Db Db;
        protected readonly Panel Content;
        protected readonly TableLayoutPanel RootLayout;

        protected BasePage(Db db, string title, string subtitle)
        {
            Db = db;
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            Padding = new Padding(26, 16, 26, 18);
            DoubleBuffered = true;

            RootLayout = new TableLayoutPanel();
            RootLayout.Dock = DockStyle.Fill;
            RootLayout.ColumnCount = 1;
            RootLayout.RowCount = 2;
            RootLayout.BackColor = Theme.Bg;
            RootLayout.Margin = new Padding(0);
            RootLayout.Padding = new Padding(0);
            RootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            RootLayout.Controls.Add(Ui.PageHeader(title, subtitle), 0, 0);

            Content = new Panel();
            Content.Dock = DockStyle.Fill;
            Content.BackColor = Theme.Bg;
            RootLayout.Controls.Add(Content, 0, 1);
            Controls.Add(RootLayout);
        }

        public virtual void ReloadData() { }
    }
}
