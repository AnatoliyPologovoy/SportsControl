using System;
using System.Collections.Generic;
using System.Data;
using System.IO;

namespace SportsAccounting.Tests
{
    /// <summary>Независимая проверка базы данных через тот же C#-слой, что и приложение.</summary>
    public static class DatabaseChecks
    {
        private static int _failed;
        private static int _passed;

        private static void Check(bool condition, string message)
        {
            if (condition) { _passed++; Console.WriteLine("OK   " + message); }
            else { _failed++; Console.WriteLine("FAIL " + message); }
        }

        private static long Count(Db db, string table)
        {
            return Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM " + table));
        }

        private static Db CopyAndOpen(string source)
        {
            string copy = Path.Combine(Path.GetTempPath(), "sports_dbcheck_" + Guid.NewGuid().ToString("N") + ".db");
            File.Copy(source, copy, true);
            return new Db(copy);
        }

        private static void Remove(Db db)
        {
            string p = db.DatabasePath;
            db.Dispose();
            try { File.Delete(p); } catch { }
        }

        public static int Main(string[] args)
        {
            string source = args.Length > 0 ? args[0] : Path.Combine(Environment.CurrentDirectory, "sports_accounting.db");
            if (!File.Exists(source))
            {
                Console.Error.WriteLine("Не найдена база: " + source);
                return 2;
            }

            Db db = CopyAndOpen(source);
            try
            {
                foreach (string table in new string[] { "sports", "disciplines", "organizations", "teams", "athletes", "team_members", "coaches", "team_coaches", "competitions", "events", "entries", "results", "awards" })
                    Check(Count(db, table) >= 10, "Строк не менее 10: " + table);
                Check(db.IntegrityCheck() == "ok", "PRAGMA integrity_check = ok");
                Check(db.ForeignKeyErrorCount() == 0, "Нарушений внешних ключей нет");

                DataTable protocol = db.Query("SELECT place, result_value, result_type FROM v_event_protocol WHERE event_id = 1 AND result_status = 'Засчитан' ORDER BY place, result_id");
                Check(protocol.Rows.Count >= 4, "В протоколе достаточно засчитанных результатов");
                Check(Convert.ToInt32(protocol.Rows[0]["place"]) == 1, "Первое место рассчитано");
                double prev = -1;
                bool sorted = true;
                foreach (DataRow row in protocol.Rows)
                {
                    double v = Convert.ToDouble(row["result_value"]);
                    if (prev >= 0 && v < prev) sorted = false;
                    prev = v;
                }
                Check(sorted, "Время в протоколе идёт по возрастанию");

                string backup = Path.Combine(Path.GetTempPath(), "sports_dbcheck_backup_" + Guid.NewGuid().ToString("N") + ".db");
                db.Backup(backup);
                Check(File.Exists(backup) && new FileInfo(backup).Length > 100000, "Резервная копия VACUUM INTO создана");
                using (Db restored = new Db(backup))
                    Check(Convert.ToInt64(restored.Scalar("SELECT COUNT(*) FROM athletes")) == 80, "Резервная копия читается и содержит данные");
                File.Delete(backup);
            }
            finally { Remove(db); }

            // Нарушения ограничений.
            db = CopyAndOpen(source);
            try
            {
                try
                {
                    db.Execute("INSERT INTO entries (event_id, athlete_id, team_id, application_date, bib_no, status) VALUES (1, 11, 4, '2026-05-01', 9999, 'Заявлена')");
                    Check(false, "Недопустимый пол должен быть отклонён");
                }
                catch (DbException ex) { Check(ex.Message.Contains("Пол"), "Триггер отклоняет недопустимый пол"); }
            }
            finally { Remove(db); }

            db = CopyAndOpen(source);
            try
            {
                try
                {
                    db.Execute("INSERT INTO events (competition_id, discipline_id, program_date, round, gender, start_time, status) VALUES (1, 1, '2027-01-01', 'Финал', 'M', '10:00', 'Запланирован')");
                    Check(false, "Дата вне периода соревнования должна быть отклонена");
                }
                catch (DbException ex) { Check(ex.Message.Contains("Дата вида программы"), "Триггер отклоняет дату вне периода"); }
            }
            finally { Remove(db); }

            db = CopyAndOpen(source);
            try
            {
                DataTable r = db.Query("SELECT r.result_id FROM results r JOIN entries en ON en.entry_id=r.entry_id JOIN events ev ON ev.event_id=en.event_id JOIN disciplines d ON d.discipline_id=ev.discipline_id WHERE ev.event_id=1 AND d.result_unit <> 'оч.' LIMIT 1");
                try
                {
                    db.Execute("UPDATE results SET penalty_points=1 WHERE result_id=?", r.Rows[0][0]);
                    Check(false, "Штраф в беговой дисциплине должен быть отклонён");
                }
                catch (DbException ex) { Check(ex.Message.Contains("Штрафные очки"), "Штраф разрешён только для очковых дисциплин"); }
            }
            finally { Remove(db); }

            db = CopyAndOpen(source);
            try
            {
                object entryId = db.Scalar("SELECT entry_id FROM results LIMIT 1");
                try
                {
                    db.Execute("UPDATE entries SET status='Снята' WHERE entry_id=?", entryId);
                    Check(false, "Снятие заявки после результата должно быть отклонено");
                }
                catch (DbException ex) { Check(ex.Message.Contains("Нельзя снять заявку"), "Нельзя снять заявку после результата"); }
            }
            finally { Remove(db); }

            db = CopyAndOpen(source);
            try
            {
                object athleteId = db.Scalar("SELECT athlete_id FROM team_members WHERE left_on IS NULL LIMIT 1");
                object teamId = db.Scalar("SELECT team_id FROM teams WHERE team_id <> (SELECT team_id FROM team_members WHERE athlete_id=? AND left_on IS NULL LIMIT 1) LIMIT 1", athleteId);
                try
                {
                    db.Execute("INSERT INTO team_members (team_id, athlete_id, joined_on, member_role) VALUES (?, ?, '2026-01-01', 'Основной')", teamId, athleteId);
                    Check(false, "Второе действующее членство должно быть отклонено");
                }
                catch (DbException ex) { Check(ex.Message.Contains("UNIQUE"), "Частичный индекс запрещает второе действующее членство"); }
            }
            finally { Remove(db); }

            db = CopyAndOpen(source);
            try
            {
                DataRow member = db.Query("SELECT team_id, athlete_id, joined_on, left_on FROM team_members WHERE left_on IS NOT NULL LIMIT 1").Rows[0];
                object otherTeam = db.Scalar("SELECT team_id FROM teams WHERE team_id <> ? LIMIT 1", member["team_id"]);
                try
                {
                    db.Execute("INSERT INTO team_members (team_id, athlete_id, joined_on, left_on, member_role) VALUES (?, ?, ?, ?, 'Основной')",
                        otherTeam, member["athlete_id"], member["joined_on"], member["left_on"]);
                    Check(false, "Пересечение периодов членства должно быть отклонено");
                }
                catch (DbException ex) { Check(ex.Message.Contains("Периоды членства"), "Триггер отклоняет пересечение периодов членства"); }
            }
            finally { Remove(db); }

            db = CopyAndOpen(source);
            try
            {
                object entryId = db.Scalar("SELECT entry_id FROM results WHERE status='Засчитан' LIMIT 1");
                try
                {
                    db.Execute("INSERT INTO results (entry_id, result_value, status) VALUES (?, 1, 'Засчитан')", entryId);
                    Check(false, "Второй результат по заявке должен быть отклонён");
                }
                catch (DbException ex) { Check(ex.Message.Contains("UNIQUE"), "Уникальный ключ entry_id запрещает второй результат"); }
            }
            finally { Remove(db); }

            db = CopyAndOpen(source);
            try
            {
                try
                {
                    db.Execute("INSERT INTO entries (event_id, athlete_id, team_id, application_date, status) VALUES (1, 11, 4, '2099-01-01', 'Заявлена')");
                    Check(false, "Заявка позже даты старта должна быть отклонена");
                }
                catch (DbException ex) { Check(ex.Message.Contains("Дата заявки"), "Триггер отклоняет заявку позже даты старта"); }
            }
            finally { Remove(db); }

            db = CopyAndOpen(source);
            try
            {
                object sportId = db.Scalar("SELECT d.sport_id FROM events ev JOIN disciplines d ON d.discipline_id=ev.discipline_id WHERE ev.event_id=1");
                object teamId = db.Scalar("SELECT team_id FROM teams WHERE sport_id<>? LIMIT 1", sportId);
                try
                {
                    db.Execute("INSERT INTO entries (event_id, athlete_id, team_id, application_date, status) VALUES (1, 11, ?, '2026-05-01', 'Заявлена')", teamId);
                    Check(false, "Чужой вид спорта должен быть отклонён");
                }
                catch (DbException ex) { Check(ex.Message.Contains("разным видам спорта"), "Триггер проверяет вид спорта команды"); }
            }
            finally { Remove(db); }

            Console.WriteLine();
            Console.WriteLine("Пройдено: " + _passed + "; ошибок: " + _failed);
            return _failed == 0 ? 0 : 1;
        }
    }
}
