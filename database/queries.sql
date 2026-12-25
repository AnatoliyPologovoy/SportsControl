-- ============================================================================
-- Примеры SQL-запросов приложения «Спортивный учёт»
-- СУБД: SQLite 3.45+ (проверено на SQLite 3.53)
-- ============================================================================

-- 1. Протокол вида программы с расчётом места.
SELECT place, athlete_name, team_name, result_value, result_unit, result_status
FROM v_event_protocol
WHERE event_id = 1
ORDER BY place NULLS LAST, result_id;

-- 2. Условный медальный зачёт соревнования (3–2–1).
SELECT team_name, gold, silver, bronze, points
FROM v_team_standings
WHERE competition_id = 1
ORDER BY points DESC, gold DESC, silver DESC, team_name;

-- 3. Сводка по соревнованиям.
SELECT title, start_date, status, events_count, entries_count, finished_count
FROM v_competition_summary
ORDER BY start_date DESC;

-- 4. Ближайшие виды программы и число заявок.
SELECT competition_title, program_date, start_time, discipline_name, gender, status, entries_count
FROM v_event_schedule
WHERE status IN ('Запланирован', 'Открыт для заявок')
ORDER BY program_date, start_time;

-- 5. Сводная статистика по видам спорта.
SELECT s.sport_name,
       COUNT(DISTINCT t.team_id) AS teams_count,
       COUNT(DISTINCT m.athlete_id) AS athletes_count,
       COUNT(DISTINCT ev.event_id) AS events_count,
       COUNT(DISTINCT en.entry_id) AS entries_count
FROM sports s
LEFT JOIN teams t ON t.sport_id = s.sport_id
LEFT JOIN team_members m ON m.team_id = t.team_id AND m.left_on IS NULL
LEFT JOIN disciplines d ON d.sport_id = s.sport_id
LEFT JOIN events ev ON ev.discipline_id = d.discipline_id
LEFT JOIN entries en ON en.event_id = ev.event_id
GROUP BY s.sport_id, s.sport_name
ORDER BY entries_count DESC, s.sport_name;

-- 6. Заявки на завершённые виды программы, по которым ещё нет результата.
SELECT competition_title, program_date, discipline_name, athlete_name, team_name, status
FROM v_entries_without_result
WHERE status <> 'Снята'
ORDER BY program_date DESC, discipline_name, athlete_name;

-- 7. Десять лучших результатов в беге на 100 м.
SELECT program_date, athlete_name, team_name, result_value, result_unit
FROM v_event_protocol
WHERE discipline_id = 1 AND result_status = 'Засчитан'
ORDER BY result_value ASC
LIMIT 10;

-- 8. Нагрузка тренеров: команды и спортсмены.
SELECT c.last_name || ' ' || c.first_name || ' ' || COALESCE(c.middle_name, '') AS coach_name,
       c.qualification,
       COUNT(DISTINCT tc.team_id) AS teams_count,
       COUNT(DISTINCT m.athlete_id) AS athletes_count
FROM coaches c
LEFT JOIN team_coaches tc ON tc.coach_id = c.coach_id AND (tc.end_date IS NULL OR tc.end_date >= date('now'))
LEFT JOIN team_members m ON m.team_id = tc.team_id AND (m.left_on IS NULL OR m.left_on >= date('now'))
GROUP BY c.coach_id, coach_name, c.qualification
ORDER BY teams_count DESC, athletes_count DESC, coach_name;

-- 9. История результатов выбранного спортсмена.
SELECT program_date, competition_title, discipline_name, result_value, result_unit,
       place, result_status, note
FROM v_event_protocol
WHERE athlete_id = 1
ORDER BY program_date DESC, event_id DESC;

-- 10. Поиск спортсменов по фрагменту фамилии (параметр передаётся из приложения).
SELECT athlete_id, last_name, first_name, middle_name, gender, birth_date
FROM athletes
WHERE last_name LIKE '%' || :pattern || '%'
ORDER BY last_name, first_name;

-- 11. Участники команды с ещё открытым периодом членства.
SELECT athlete_name, gender, joined_on, member_role
FROM v_active_rosters
WHERE team_id = 1
ORDER BY athlete_name;

-- 12. Соревнования, в которых пока нет ни одного завершённого результата.
SELECT c.title, c.start_date, c.status
FROM competitions c
WHERE NOT EXISTS (
    SELECT 1
    FROM events ev
    JOIN entries en ON en.event_id = ev.event_id
    JOIN results r ON r.entry_id = en.entry_id
    WHERE ev.competition_id = c.competition_id
      AND r.status = 'Засчитан'
)
ORDER BY c.start_date;

-- 13. Примеры DML с откатом (демонстрация, не изменяет базу).
-- BEGIN;
-- INSERT INTO athletes (last_name, first_name, middle_name, gender, birth_date)
-- VALUES ('Новикова', 'Анна', 'Петровна', 'F', '2005-04-12');
-- UPDATE results SET note = 'Результат проверен главным судьёй' WHERE result_id = 1;
-- DELETE FROM awards WHERE award_id = 1;
-- ROLLBACK;

-- 14. Проверка ссылочной целостности и индексов.
-- PRAGMA foreign_key_check;
-- PRAGMA integrity_check;
-- EXPLAIN QUERY PLAN
-- SELECT * FROM entries WHERE event_id = 1;
