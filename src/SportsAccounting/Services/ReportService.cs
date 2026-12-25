using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

namespace SportsAccounting
{
    public class ReportInfo
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public string FilterKind { get; set; }

        public ReportInfo(string key, string title, string filterKind)
        {
            Key = key; Title = title; FilterKind = filterKind;
        }
    }

    public class ReportData
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public DataTable Table { get; set; }
    }

    /// <summary>Готовые отчёты, CSV/HTML-экспорт и вспомогательные выборки.</summary>
    public static class ReportService
    {
        public static readonly ReportInfo[] Reports = new ReportInfo[]
        {
            new ReportInfo("standings", "Медальный зачёт соревнования", "competition"),
            new ReportInfo("summary", "Сводка по соревнованиям", null),
            new ReportInfo("athlete_stats", "Статистика спортсменов", null),
            new ReportInfo("schedule", "Календарь видов программы", null),
            new ReportInfo("coach_load", "Нагрузка тренеров", null),
            new ReportInfo("best_results", "Лучшие результаты по дисциплине", "discipline"),
            new ReportInfo("without_result", "Заявки без результата", null),
            new ReportInfo("awards", "Награды соревнования", "competition")
        };

        public static ReportInfo Find(string title)
        {
            for (int i = 0; i < Reports.Length; i++)
                if (Reports[i].Title == title) return Reports[i];
            return Reports[0];
        }

        public static List<Choice> FilterOptions(Db db, string kind)
        {
            List<Choice> list = new List<Choice>();
            if (kind == "competition")
            {
                foreach (DataRow r in db.Query("SELECT competition_id, title, start_date FROM competitions ORDER BY start_date DESC, competition_id DESC").Rows)
                    list.Add(new Choice(Convert.ToString(r["title"]) + " — " + InputRules.DateText(r["start_date"]), r["competition_id"]));
            }
            else if (kind == "discipline")
            {
                foreach (DataRow r in db.Query("SELECT d.discipline_id, s.sport_name, d.discipline_name FROM disciplines d " +
                                               "JOIN sports s ON s.sport_id=d.sport_id ORDER BY s.sport_name, d.discipline_name").Rows)
                    list.Add(new Choice(Convert.ToString(r["sport_name"]) + " — " + Convert.ToString(r["discipline_name"]), r["discipline_id"]));
            }
            return list;
        }

        public static ReportData Build(Db db, string key, long? filterId)
        {
            if (key == "standings") return Standings(db, filterId);
            if (key == "summary") return Summary(db);
            if (key == "athlete_stats") return AthleteStats(db);
            if (key == "schedule") return Schedule(db);
            if (key == "coach_load") return CoachLoad(db);
            if (key == "best_results") return BestResults(db, filterId);
            if (key == "without_result") return WithoutResult(db);
            if (key == "awards") return Awards(db, filterId);
            return Summary(db);
        }

        private static ReportData Standings(Db db, long? filterId)
        {
            DataTable t = db.Query("SELECT team_name AS \"Команда\", gold AS \"1-е\", silver AS \"2-е\", bronze AS \"3-е\", points AS \"Очки\" " +
                "FROM v_team_standings WHERE competition_id=? ORDER BY points DESC, gold DESC, silver DESC, team_name", filterId);
            string subtitle = "Условная шкала 3–2–1";
            if (filterId.HasValue)
            {
                object title = db.Scalar("SELECT title FROM competitions WHERE competition_id=?", filterId.Value);
                if (title != null) subtitle = Convert.ToString(title) + " · " + subtitle;
            }
            return new ReportData { Key = "standings", Title = "Медальный зачёт", Subtitle = subtitle, Table = t };
        }

        private static ReportData Summary(Db db)
        {
            DataTable raw = db.Query("SELECT title, start_date, end_date, city, events_count, entries_count, finished_count, status " +
                "FROM v_competition_summary ORDER BY start_date DESC, competition_id DESC");
            DataTable t = new DataTable();
            t.Columns.Add("Соревнование"); t.Columns.Add("Период"); t.Columns.Add("Город"); t.Columns.Add("Видов");
            t.Columns.Add("Заявок"); t.Columns.Add("Итогов"); t.Columns.Add("Статус");
            foreach (DataRow r in raw.Rows)
                t.Rows.Add(r["title"], InputRules.PeriodText(r["start_date"], r["end_date"]), r["city"], r["events_count"],
                    r["entries_count"], r["finished_count"], r["status"]);
            return new ReportData { Key = "summary", Title = "Сводка по соревнованиям", Subtitle = "Основные показатели по всем соревнованиям", Table = t };
        }

        private static ReportData AthleteStats(Db db)
        {
            DataTable raw = db.Query("SELECT last_name, first_name, middle_name, gender, starts_count, finishes_count, wins_count, " +
                "top3_count, avg_place FROM v_athlete_stats ORDER BY wins_count DESC, top3_count DESC, avg_place IS NULL, avg_place, last_name, first_name LIMIT 60");
            DataTable t = new DataTable();
            t.Columns.Add("Спортсмен"); t.Columns.Add("Пол"); t.Columns.Add("Стартов"); t.Columns.Add("Зачтено");
            t.Columns.Add("Побед"); t.Columns.Add("Топ-3"); t.Columns.Add("Среднее место");
            foreach (DataRow r in raw.Rows)
                t.Rows.Add((Convert.ToString(r["last_name"]) + " " + Convert.ToString(r["first_name"]) + " " + Convert.ToString(r["middle_name"])).Trim(),
                    Convert.ToString(r["gender"]) == "M" ? "М" : "Ж", r["starts_count"], r["finishes_count"], r["wins_count"],
                    r["top3_count"], r["avg_place"] == DBNull.Value ? "—" : Convert.ToString(r["avg_place"], CultureInfo.InvariantCulture).Replace('.', ','));
            return new ReportData { Key = "athlete_stats", Title = "Статистика спортсменов", Subtitle = "Рейтинг по числу побед и попаданий в тройку призёров · топ-60", Table = t };
        }

        private static ReportData Schedule(Db db)
        {
            DataTable raw = db.Query("SELECT program_date, start_time, competition_title, discipline_name, round, gender, status " +
                "FROM v_event_schedule ORDER BY program_date, start_time, event_id");
            DataTable t = new DataTable();
            t.Columns.Add("Дата"); t.Columns.Add("Время"); t.Columns.Add("Соревнование"); t.Columns.Add("Вид программы");
            t.Columns.Add("Этап"); t.Columns.Add("Категория"); t.Columns.Add("Статус");
            foreach (DataRow r in raw.Rows)
                t.Rows.Add(InputRules.DateText(r["program_date"]), r["start_time"], r["competition_title"], r["discipline_name"],
                    r["round"], InputRules.EventGenderShort(r["gender"]), r["status"]);
            return new ReportData { Key = "schedule", Title = "Календарь видов программы", Subtitle = "Все запланированные и завершённые старты", Table = t };
        }

        private static ReportData CoachLoad(Db db)
        {
            DataTable raw = db.Query("SELECT c.last_name, c.first_name, c.middle_name, c.qualification, " +
                "COUNT(DISTINCT tc.team_id) AS teams_count, COUNT(DISTINCT m.athlete_id) AS athletes_count " +
                "FROM coaches c LEFT JOIN team_coaches tc ON tc.coach_id=c.coach_id AND (tc.end_date IS NULL OR tc.end_date>=date('now')) " +
                "LEFT JOIN team_members m ON m.team_id=tc.team_id AND (m.left_on IS NULL OR m.left_on>=date('now')) " +
                "GROUP BY c.coach_id, c.last_name, c.first_name, c.middle_name, c.qualification " +
                "ORDER BY teams_count DESC, athletes_count DESC, c.last_name, c.first_name");
            DataTable t = new DataTable();
            t.Columns.Add("Тренер"); t.Columns.Add("Квалификация"); t.Columns.Add("Команд"); t.Columns.Add("Спортсменов");
            foreach (DataRow r in raw.Rows)
                t.Rows.Add((Convert.ToString(r["last_name"]) + " " + Convert.ToString(r["first_name"]) + " " + Convert.ToString(r["middle_name"])).Trim(),
                    r["qualification"], r["teams_count"], r["athletes_count"]);
            return new ReportData { Key = "coach_load", Title = "Нагрузка тренеров", Subtitle = "Количество действующих команд и спортсменов", Table = t };
        }

        private static ReportData BestResults(Db db, long? filterId)
        {
            DataTable raw = db.Query("SELECT program_date, competition_title, athlete_name, team_name, result_value, result_type, result_unit, place " +
                "FROM v_event_protocol WHERE discipline_id=? AND result_status='Засчитан' " +
                "ORDER BY ranking_value * CASE WHEN result_type='TIME' THEN 1 ELSE -1 END LIMIT 30", filterId);
            DataTable t = new DataTable();
            t.Columns.Add("Дата"); t.Columns.Add("Соревнование"); t.Columns.Add("Спортсмен"); t.Columns.Add("Команда");
            t.Columns.Add("Результат"); t.Columns.Add("Место");
            foreach (DataRow r in raw.Rows)
                t.Rows.Add(InputRules.DateText(r["program_date"]), r["competition_title"], r["athlete_name"], r["team_name"],
                    InputRules.FormatResult(r["result_value"], Convert.ToString(r["result_type"]), Convert.ToString(r["result_unit"])), r["place"]);
            string subtitle = "Топ-30";
            if (filterId.HasValue)
            {
                DataTable d = db.Query("SELECT s.sport_name, d.discipline_name, d.result_unit FROM disciplines d JOIN sports s ON s.sport_id=d.sport_id WHERE d.discipline_id=?", filterId.Value);
                if (d.Rows.Count > 0) subtitle = Convert.ToString(d.Rows[0]["sport_name"]) + " · " + Convert.ToString(d.Rows[0]["discipline_name"]) + " · " + Convert.ToString(d.Rows[0]["result_unit"]) + " · топ-30";
            }
            return new ReportData { Key = "best_results", Title = "Лучшие результаты", Subtitle = subtitle, Table = t };
        }

        private static ReportData WithoutResult(Db db)
        {
            DataTable raw = db.Query("SELECT competition_title, program_date, discipline_name, athlete_name, team_name, status FROM v_entries_without_result " +
                "WHERE status<>'Снята' ORDER BY program_date DESC, discipline_name, athlete_name");
            DataTable t = new DataTable();
            t.Columns.Add("Соревнование"); t.Columns.Add("Дата"); t.Columns.Add("Вид программы"); t.Columns.Add("Спортсмен");
            t.Columns.Add("Команда"); t.Columns.Add("Статус заявки");
            foreach (DataRow r in raw.Rows)
                t.Rows.Add(r["competition_title"], InputRules.DateText(r["program_date"]), r["discipline_name"], r["athlete_name"], r["team_name"], r["status"]);
            return new ReportData { Key = "without_result", Title = "Заявки без результата", Subtitle = "Участники без внесённого результата", Table = t };
        }

        private static ReportData Awards(Db db, long? filterId)
        {
            DataTable raw = db.Query("SELECT a.awarded_on, a.award_title, p.athlete_name, p.team_name, p.discipline_name " +
                "FROM awards a JOIN results r ON r.result_id=a.result_id JOIN entries en ON en.entry_id=r.entry_id " +
                "JOIN events ev ON ev.event_id=en.event_id JOIN v_event_protocol p ON p.entry_id=en.entry_id " +
                "WHERE ev.competition_id=? ORDER BY a.awarded_on, a.award_title, p.place", filterId);
            DataTable t = new DataTable();
            t.Columns.Add("Дата"); t.Columns.Add("Награда"); t.Columns.Add("Спортсмен"); t.Columns.Add("Команда"); t.Columns.Add("Дисциплина");
            foreach (DataRow r in raw.Rows)
                t.Rows.Add(InputRules.DateText(r["awarded_on"]), r["award_title"], r["athlete_name"], r["team_name"], r["discipline_name"]);
            string subtitle = "Награды соревнования";
            if (filterId.HasValue)
            {
                object title = db.Scalar("SELECT title FROM competitions WHERE competition_id=?", filterId.Value);
                if (title != null) subtitle = Convert.ToString(title);
            }
            return new ReportData { Key = "awards", Title = "Награды соревнования", Subtitle = subtitle, Table = t };
        }

        public static string ExportCsv(ReportData report)
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "exports");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, report.Key + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(String.Join(";", ColumnNames(report.Table)));
            foreach (DataRow row in report.Table.Rows)
            {
                string[] values = new string[report.Table.Columns.Count];
                for (int i = 0; i < values.Length; i++)
                    values[i] = Convert.ToString(row[i] == DBNull.Value ? "" : row[i]).Replace("\"", "\"\"");
                sb.AppendLine("\"" + String.Join("\";\"", values) + "\"");
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            return path;
        }

        private static string[] ColumnNames(DataTable table)
        {
            string[] names = new string[table.Columns.Count];
            for (int i = 0; i < names.Length; i++) names[i] = table.Columns[i].ColumnName;
            return names;
        }

        public static string ExportHtml(ReportData report)
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "exports");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, report.Key + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<!doctype html><html lang=\"ru\"><head><meta charset=\"utf-8\">");
            sb.AppendLine("<title>" + WebUtility.HtmlEncode(report.Title) + "</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("@page { size: A4 landscape; margin: 12mm; }");
            sb.AppendLine("body { font-family: 'Times New Roman', serif; color: #17324D; margin: 32px; }");
            sb.AppendLine("h1 { font-size: 22pt; margin: 0 0 6px; }");
            sb.AppendLine("p.sub { color: #607386; margin: 0 0 20px; font-size: 12pt; }");
            sb.AppendLine("table { border-collapse: collapse; width: 100%; font-size: 10pt; }");
            sb.AppendLine("th { background: #173B5D; color: #fff; padding: 8px 7px; text-align: left; }");
            sb.AppendLine("td { border-bottom: 1px solid #D8E2EC; padding: 7px; vertical-align: top; }");
            sb.AppendLine("tr:nth-child(even) td { background: #F4F8FC; }");
            sb.AppendLine(".footer { margin-top: 18px; color: #607386; font-size: 9pt; }");
            sb.AppendLine("</style></head><body>");
            sb.AppendLine("<h1>" + WebUtility.HtmlEncode(report.Title) + "</h1>");
            sb.AppendLine("<p class=\"sub\">" + WebUtility.HtmlEncode(report.Subtitle) + "</p>");
            sb.AppendLine("<table><thead><tr>");
            foreach (DataColumn col in report.Table.Columns)
                sb.AppendLine("<th>" + WebUtility.HtmlEncode(col.ColumnName) + "</th>");
            sb.AppendLine("</tr></thead><tbody>");
            foreach (DataRow row in report.Table.Rows)
            {
                sb.Append("<tr>");
                foreach (object value in row.ItemArray)
                    sb.Append("<td>" + WebUtility.HtmlEncode(value == DBNull.Value ? String.Empty : Convert.ToString(value)) + "</td>");
                sb.AppendLine("</tr>");
            }
            sb.AppendLine("</tbody></table>");
            sb.AppendLine("<p class=\"footer\">Сформировано: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm") + ". Источник: база данных «Спортивный учёт» (SQLite).</p>");
            sb.AppendLine("</body></html>");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            return path;
        }
    }
}
