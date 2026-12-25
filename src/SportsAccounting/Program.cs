using System;
using System.IO;
using System.Windows.Forms;

namespace SportsAccounting
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show("Непредвиденная ошибка:\n" + e.Exception.Message, "Спортивный учёт",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            try
            {
                string dbPath = FindDatabase();
                if (dbPath == null || !File.Exists(dbPath))
                {
                    MessageBox.Show("Не найден файл sports_accounting.db. Поместите его рядом с приложением.",
                        "Спортивный учёт", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                using (Db db = new Db(dbPath))
                {
                    string startPage = "overview";
                    if (args != null && args.Length >= 2 && args[0] == "--page") startPage = args[1];
                    Application.Run(new MainForm(db, startPage));
                }
            }
            catch (DbException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка запуска", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string FindDatabase()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            for (int i = 0; i < 4; i++)
            {
                string candidate = Path.Combine(dir, "sports_accounting.db");
                if (File.Exists(candidate)) return candidate;
                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent == null) break;
                dir = parent.FullName;
            }
            string current = Path.Combine(Environment.CurrentDirectory, "sports_accounting.db");
            if (File.Exists(current)) return current;
            return null;
        }
    }
}
