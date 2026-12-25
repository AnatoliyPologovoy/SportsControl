using System;
using System.Data;
using System.IO;
using System.Net;
using System.Text;

namespace SportsAccounting
{
    public static class ProtocolService
    {
        public static string Export(Db db, long eventId)
        {
            DataRow info = db.Query(
                "SELECT c.title AS competition_title, ev.round, ev.program_date, ev.start_time, " +
                "d.discipline_name, d.result_type, d.result_unit " +
                "FROM events ev JOIN competitions c ON c.competition_id=ev.competition_id " +
                "JOIN disciplines d ON d.discipline_id=ev.discipline_id WHERE ev.event_id=?", eventId).Rows[0];

            DataTable rows = db.Query(
                "SELECT en.entry_id, en.bib_no, en.status AS entry_status, a.last_name, a.first_name, a.middle_name, " +
                "t.team_name, r.result_value, r.penalty_points, r.status AS result_status, p.place " +
                "FROM entries en JOIN athletes a ON a.athlete_id=en.athlete_id JOIN teams t ON t.team_id=en.team_id " +
                "LEFT JOIN results r ON r.entry_id=en.entry_id LEFT JOIN v_event_protocol p ON p.entry_id=en.entry_id " +
                "WHERE en.event_id=? ORDER BY CASE WHEN p.place IS NULL THEN 1 ELSE 0 END, p.place, " +
                "CASE WHEN en.bib_no IS NULL THEN 1 ELSE 0 END, en.bib_no, a.last_name, a.first_name", eventId);

            StringBuilder html = new StringBuilder();
            html.AppendLine("<!doctype html><html lang=\"ru\"><head><meta charset=\"utf-8\">");
            html.AppendLine("<title>Протокол — " + WebUtility.HtmlEncode(Convert.ToString(info["discipline_name"])) + "</title>");
            html.AppendLine("<style>");
            html.AppendLine("@page { size: A4 landscape; margin: 12mm; }");
            html.AppendLine("body { font-family: 'Times New Roman', serif; color: #17324D; margin: 28px; }");
            html.AppendLine("h1 { text-align: center; font-size: 20pt; margin: 0 0 4px; }");
            html.AppendLine("h2 { text-align: center; font-size: 14pt; font-weight: normal; margin: 0 0 18px; }");
            html.AppendLine("table { border-collapse: collapse; width: 100%; font-size: 11pt; }");
            html.AppendLine("th { background: #173B5D; color: #fff; padding: 7px; }");
            html.AppendLine("td { border-bottom: 1px solid #BDCCD9; padding: 7px; }");
            html.AppendLine("td.num { text-align: center; white-space: nowrap; }");
            html.AppendLine("tr:nth-child(even) td { background: #F4F8FC; }");
            html.AppendLine(".sign { display: flex; justify-content: space-between; margin-top: 42px; font-size: 12pt; }");
            html.AppendLine(".footer { margin-top: 20px; color: #607386; font-size: 9pt; }");
            html.AppendLine("</style></head><body>");
            html.AppendLine("<h1>ПРОТОКОЛ</h1>");
            html.AppendLine("<h2>" + WebUtility.HtmlEncode(Convert.ToString(info["competition_title"])) + "<br>" +
                WebUtility.HtmlEncode(Convert.ToString(info["discipline_name"])) + " · " +
                WebUtility.HtmlEncode(Convert.ToString(info["round"])) + " · " +
                InputRules.DateText(info["program_date"]) + "</h2>");
            html.AppendLine("<table><thead><tr><th>Место</th><th>№</th><th>Спортсмен</th><th>Команда</th>" +
                            "<th>Результат</th><th>Штраф</th><th>Статус</th><th>Заявка</th></tr></thead><tbody>");
            foreach (DataRow row in rows.Rows)
            {
                string fio = (Convert.ToString(row["last_name"]) + " " + Convert.ToString(row["first_name"]) + " " +
                              Convert.ToString(row["middle_name"])).Trim();
                string result = InputRules.FormatResult(row["result_value"], Convert.ToString(info["result_type"]), Convert.ToString(info["result_unit"]));
                html.Append("<tr>");
                html.Append("<td>" + (row["place"] == DBNull.Value ? String.Empty : WebUtility.HtmlEncode(Convert.ToString(row["place"]))) + "</td>");
                html.Append("<td>" + (row["bib_no"] == DBNull.Value ? String.Empty : WebUtility.HtmlEncode(Convert.ToString(row["bib_no"]))) + "</td>");
                html.Append("<td>" + WebUtility.HtmlEncode(fio) + "</td>");
                html.Append("<td>" + WebUtility.HtmlEncode(Convert.ToString(row["team_name"])) + "</td>");
                html.Append("<td class=\"num\">" + WebUtility.HtmlEncode(result) + "</td>");
                html.Append("<td class=\"num\">" + WebUtility.HtmlEncode(InputRules.FormatPenalty(row["penalty_points"])) + "</td>");
                html.Append("<td>" + WebUtility.HtmlEncode(InputRules.NullText(row["result_status"])) + "</td>");
                html.Append("<td>" + WebUtility.HtmlEncode(Convert.ToString(row["entry_status"])) + "</td>");
                html.AppendLine("</tr>");
            }
            html.AppendLine("</tbody></table>");
            html.AppendLine("<div class=\"sign\"><div>Главный судья ____________________</div><div>Секретарь ____________________</div></div>");
            html.AppendLine("<p class=\"footer\">Сформировано приложением «Спортивный учёт». Подписи проставляются от руки.</p>");
            html.AppendLine("</body></html>");

            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "exports");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "protocol_" + eventId + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html");
            File.WriteAllText(path, html.ToString(), new UTF8Encoding(false));
            return path;
        }
    }
}
