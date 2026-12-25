using System;
using System.Data;
using System.IO;

namespace SportsAccounting.Tests
{
    /// <summary>Проверка всех отчётов и формирователя HTML-протокола.</summary>
    public static class ReportChecks
    {
        private static int _failed;
        private static int _passed;

        private static void Check(bool condition, string message)
        {
            if (condition) { _passed++; Console.WriteLine("OK   " + message); }
            else { _failed++; Console.WriteLine("FAIL " + message); }
        }

        public static int Main(string[] args)
        {
            string source = args.Length > 0 ? args[0] : Path.Combine(Environment.CurrentDirectory, "sports_accounting.db");
            string copy = Path.Combine(Path.GetTempPath(), "sports_reportcheck_" + Guid.NewGuid().ToString("N") + ".db");
            File.Copy(source, copy, true);
            try
            {
                using (Db db = new Db(copy))
                {
                    foreach (ReportInfo info in ReportService.Reports)
                    {
                        if (String.IsNullOrEmpty(info.FilterKind))
                        {
                            ReportData report = ReportService.Build(db, info.Key, null);
                            Check(report.Table.Columns.Count > 0, "Отчёт строится: " + info.Title + " (строк " + report.Table.Rows.Count + ")");
                        }
                        else
                        {
                            var options = ReportService.FilterOptions(db, info.FilterKind);
                            Check(options.Count > 0, "Есть фильтры: " + info.Title);
                            int n = 0;
                            foreach (Choice option in options)
                            {
                                ReportData report = ReportService.Build(db, info.Key, Convert.ToInt64(option.Value));
                                if (report.Table.Columns.Count == 0) { Check(false, "Пустая структура: " + info.Title + " / " + option.Text); break; }
                                n++;
                            }
                            Check(n == options.Count, "Отчёт строится по всем фильтрам: " + info.Title + " (" + n + ")");
                        }
                    }

                    ReportData summary = ReportService.Build(db, "summary", null);
                    string csv = ReportService.ExportCsv(summary);
                    Check(File.Exists(csv) && new FileInfo(csv).Length > 100, "CSV-экспорт создан");
                    string html = ReportService.ExportHtml(summary);
                    Check(File.Exists(html) && File.ReadAllText(html).Contains("Сводка по соревнованиям"), "HTML-экспорт создан");
                    File.Delete(csv); File.Delete(html);

                    long eventId = Convert.ToInt64(db.Scalar("SELECT event_id FROM events WHERE EXISTS (SELECT 1 FROM entries en WHERE en.event_id=events.event_id) LIMIT 1"));
                    string protocol = ProtocolService.Export(db, eventId);
                    string phtml = File.ReadAllText(protocol);
                    Check(File.Exists(protocol) && phtml.Contains("ПРОТОКОЛ") && phtml.Contains("Главный судья"), "Протокол HTML создан");
                    File.Delete(protocol);
                }
            }
            finally
            {
                try { File.Delete(copy); } catch { }
            }
            Console.WriteLine();
            Console.WriteLine("Пройдено: " + _passed + "; ошибок: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
