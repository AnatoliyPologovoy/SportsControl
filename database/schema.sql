-- ============================================================================
-- Учёт спортивных соревнований, участников и результатов
-- Физическая схема базы данных (SQLite 3)
-- ============================================================================
PRAGMA foreign_keys = ON;

CREATE TABLE sports (
    sport_id        INTEGER PRIMARY KEY AUTOINCREMENT,
    sport_name      TEXT NOT NULL UNIQUE CHECK (length(trim(sport_name)) >= 3),
    description     TEXT
);

CREATE TABLE disciplines (
    discipline_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    sport_id        INTEGER NOT NULL,
    discipline_name TEXT NOT NULL,
    result_type     TEXT NOT NULL CHECK (result_type IN ('TIME', 'SCORE')),
    result_unit     TEXT NOT NULL CHECK (length(trim(result_unit)) > 0),
    UNIQUE (sport_id, discipline_name),
    FOREIGN KEY (sport_id) REFERENCES sports (sport_id) ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE organizations (
    organization_id INTEGER PRIMARY KEY AUTOINCREMENT,
    name            TEXT NOT NULL UNIQUE,
    short_name      TEXT NOT NULL,
    org_type        TEXT NOT NULL CHECK (org_type IN (
                        'Клуб', 'Спортивная школа', 'СШОР', 'Академия', 'Федерация',
                        'Университетский клуб')),
    city            TEXT NOT NULL,
    phone           TEXT,
    email           TEXT,
    CHECK (email IS NULL OR email LIKE '%_@_%._%')
);

CREATE TABLE teams (
    team_id         INTEGER PRIMARY KEY AUTOINCREMENT,
    organization_id INTEGER NOT NULL,
    sport_id        INTEGER NOT NULL,
    team_name       TEXT NOT NULL,
    gender          TEXT NOT NULL CHECK (gender IN ('M', 'F', 'MIX')),
    age_group       TEXT NOT NULL,
    is_active       INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    UNIQUE (organization_id, sport_id, team_name, gender, age_group),
    FOREIGN KEY (organization_id) REFERENCES organizations (organization_id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    FOREIGN KEY (sport_id) REFERENCES sports (sport_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE athletes (
    athlete_id      INTEGER PRIMARY KEY AUTOINCREMENT,
    last_name       TEXT NOT NULL CHECK (length(trim(last_name)) >= 2),
    first_name      TEXT NOT NULL CHECK (length(trim(first_name)) >= 2),
    middle_name     TEXT,
    gender          TEXT NOT NULL CHECK (gender IN ('M', 'F')),
    birth_date      TEXT NOT NULL CHECK (
                        birth_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'
                        AND birth_date BETWEEN '1940-01-01' AND '2020-12-31'),
    email           TEXT,
    phone           TEXT,
    CHECK (email IS NULL OR email LIKE '%_@_%._%')
);

CREATE TABLE team_members (
    team_id         INTEGER NOT NULL,
    athlete_id      INTEGER NOT NULL,
    joined_on       TEXT NOT NULL CHECK (joined_on GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    left_on         TEXT CHECK (left_on IS NULL OR left_on GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    member_role     TEXT NOT NULL DEFAULT 'Основной' CHECK (member_role IN ('Основной', 'Резерв')),
    PRIMARY KEY (team_id, athlete_id, joined_on),
    CHECK (left_on IS NULL OR left_on >= joined_on),
    FOREIGN KEY (team_id) REFERENCES teams (team_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (athlete_id) REFERENCES athletes (athlete_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE coaches (
    coach_id        INTEGER PRIMARY KEY AUTOINCREMENT,
    last_name       TEXT NOT NULL CHECK (length(trim(last_name)) >= 2),
    first_name      TEXT NOT NULL CHECK (length(trim(first_name)) >= 2),
    middle_name     TEXT,
    phone           TEXT,
    email           TEXT,
    qualification   TEXT NOT NULL CHECK (qualification IN (
                        'Высшая категория', 'Первая категория', 'Вторая категория', 'Без категории')),
    CHECK (email IS NULL OR email LIKE '%_@_%._%')
);

CREATE TABLE team_coaches (
    team_id         INTEGER NOT NULL,
    coach_id        INTEGER NOT NULL,
    coach_role      TEXT NOT NULL CHECK (coach_role IN ('Главный тренер', 'Тренер', 'Тренер по ОФП')),
    start_date      TEXT NOT NULL CHECK (start_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    end_date        TEXT CHECK (end_date IS NULL OR end_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    PRIMARY KEY (team_id, coach_id, start_date),
    CHECK (end_date IS NULL OR end_date >= start_date),
    FOREIGN KEY (team_id) REFERENCES teams (team_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (coach_id) REFERENCES coaches (coach_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE competitions (
    competition_id  INTEGER PRIMARY KEY AUTOINCREMENT,
    title           TEXT NOT NULL CHECK (length(trim(title)) >= 5),
    start_date      TEXT NOT NULL CHECK (start_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    end_date        TEXT NOT NULL CHECK (end_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    city            TEXT NOT NULL,
    venue           TEXT NOT NULL,
    level           TEXT NOT NULL CHECK (level IN (
                        'Университетский', 'Городской', 'Региональный', 'Межрегиональный')),
    status          TEXT NOT NULL DEFAULT 'Планируется' CHECK (status IN (
                        'Планируется', 'Проводится', 'Завершено', 'Отменено')),
    organizer_id    INTEGER NOT NULL,
    description     TEXT,
    CHECK (end_date >= start_date),
    FOREIGN KEY (organizer_id) REFERENCES organizations (organization_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE events (
    event_id        INTEGER PRIMARY KEY AUTOINCREMENT,
    competition_id  INTEGER NOT NULL,
    discipline_id   INTEGER NOT NULL,
    program_date    TEXT NOT NULL CHECK (program_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    round           TEXT NOT NULL DEFAULT 'Финал',
    gender          TEXT NOT NULL CHECK (gender IN ('M', 'F', 'MIX')),
    start_time      TEXT NOT NULL CHECK (start_time GLOB '[0-9][0-9]:[0-9][0-9]'),
    status          TEXT NOT NULL DEFAULT 'Запланирован' CHECK (status IN (
                        'Запланирован', 'Открыт для заявок', 'Завершён', 'Отменён')),
    UNIQUE (competition_id, discipline_id, program_date, round, gender),
    FOREIGN KEY (competition_id) REFERENCES competitions (competition_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (discipline_id) REFERENCES disciplines (discipline_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE entries (
    entry_id        INTEGER PRIMARY KEY AUTOINCREMENT,
    event_id        INTEGER NOT NULL,
    athlete_id      INTEGER NOT NULL,
    team_id         INTEGER NOT NULL,
    application_date TEXT NOT NULL DEFAULT (date('now'))
        CHECK (application_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    bib_no          INTEGER CHECK (bib_no IS NULL OR bib_no > 0),
    status          TEXT NOT NULL DEFAULT 'Заявлена' CHECK (status IN (
                        'Заявлена', 'Подтверждена', 'Снята')),
    note            TEXT,
    UNIQUE (event_id, athlete_id),
    UNIQUE (event_id, bib_no),
    FOREIGN KEY (event_id) REFERENCES events (event_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (athlete_id) REFERENCES athletes (athlete_id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    FOREIGN KEY (team_id) REFERENCES teams (team_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE results (
    result_id       INTEGER PRIMARY KEY AUTOINCREMENT,
    entry_id        INTEGER NOT NULL UNIQUE,
    result_value    REAL,
    penalty_points  REAL NOT NULL DEFAULT 0 CHECK (penalty_points >= 0),
    status          TEXT NOT NULL CHECK (status IN (
                        'Засчитан', 'Не завершил', 'Дисквалифицирован', 'Не стартовал')),
    note            TEXT,
    recorded_at     TEXT NOT NULL DEFAULT (datetime('now')),
    CHECK ((status = 'Засчитан' AND result_value IS NOT NULL AND result_value > 0)
           OR (status <> 'Засчитан' AND result_value IS NULL)),
    FOREIGN KEY (entry_id) REFERENCES entries (entry_id)
        ON UPDATE CASCADE ON DELETE CASCADE
);

CREATE TABLE awards (
    award_id        INTEGER PRIMARY KEY AUTOINCREMENT,
    result_id       INTEGER NOT NULL,
    award_type      TEXT NOT NULL CHECK (award_type IN ('Медаль', 'Диплом', 'Кубок', 'Приз')),
    award_title     TEXT NOT NULL,
    awarded_on      TEXT NOT NULL CHECK (awarded_on GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'),
    UNIQUE (result_id, award_type, award_title),
    FOREIGN KEY (result_id) REFERENCES results (result_id)
        ON UPDATE CASCADE ON DELETE CASCADE
);

-- Индексы по внешним ключам и полям поиска/сортировки -----------------------
CREATE INDEX idx_disciplines_sport ON disciplines (sport_id);
CREATE INDEX idx_teams_org_sport ON teams (organization_id, sport_id);
CREATE INDEX idx_athletes_name ON athletes (last_name, first_name);
CREATE INDEX idx_team_members_athlete ON team_members (athlete_id);
CREATE INDEX idx_team_coaches_coach ON team_coaches (coach_id);
CREATE INDEX idx_competitions_dates ON competitions (start_date, end_date);
CREATE INDEX idx_competitions_status ON competitions (status);
CREATE INDEX idx_events_competition_date ON events (competition_id, program_date);
CREATE INDEX idx_events_discipline ON events (discipline_id);
CREATE INDEX idx_entries_event ON entries (event_id);
CREATE INDEX idx_entries_team ON entries (team_id);
CREATE INDEX idx_results_entry ON results (entry_id);
CREATE INDEX idx_awards_result ON awards (result_id);

-- В один момент времени спортсмен может выступать только за одну команду ---
CREATE UNIQUE INDEX ux_team_members_active
    ON team_members (athlete_id)
    WHERE left_on IS NULL;

-- Триггеры проверки дат соревнования --------------------------------------
CREATE TRIGGER trg_events_date_insert
BEFORE INSERT ON events
BEGIN
    SELECT CASE
        WHEN NEW.program_date < (SELECT start_date FROM competitions WHERE competition_id = NEW.competition_id)
          OR NEW.program_date > (SELECT end_date   FROM competitions WHERE competition_id = NEW.competition_id)
        THEN RAISE(ABORT, 'Дата вида программы должна входить в период соревнования')
    END;
END;

CREATE TRIGGER trg_events_date_update
BEFORE UPDATE OF competition_id, program_date ON events
BEGIN
    SELECT CASE
        WHEN NEW.program_date < (SELECT start_date FROM competitions WHERE competition_id = NEW.competition_id)
          OR NEW.program_date > (SELECT end_date   FROM competitions WHERE competition_id = NEW.competition_id)
        THEN RAISE(ABORT, 'Дата вида программы должна входить в период соревнования')
    END;
END;

-- Триггеры непересекающихся периодов членства в командах --------------------
CREATE TRIGGER trg_team_members_overlap_insert
BEFORE INSERT ON team_members
BEGIN
    SELECT CASE
        WHEN EXISTS (
            SELECT 1 FROM team_members m
            WHERE m.athlete_id = NEW.athlete_id
              AND NOT (COALESCE(m.left_on, '9999-12-31') < NEW.joined_on
                       OR NEW.left_on < m.joined_on)
        )
        THEN RAISE(ABORT, 'Периоды членства в разных командах не должны пересекаться')
    END;
END;

CREATE TRIGGER trg_team_members_overlap_update
BEFORE UPDATE OF athlete_id, joined_on, left_on ON team_members
BEGIN
    SELECT CASE
        WHEN EXISTS (
            SELECT 1 FROM team_members m
            WHERE m.athlete_id = NEW.athlete_id
              AND NOT (m.team_id = OLD.team_id
                       AND m.athlete_id = OLD.athlete_id
                       AND m.joined_on = OLD.joined_on)
              AND NOT (COALESCE(m.left_on, '9999-12-31') < NEW.joined_on
                       OR NEW.left_on < m.joined_on)
        )
        THEN RAISE(ABORT, 'Периоды членства в разных командах не должны пересекаться')
    END;
END;

-- Проверка допустимости заявки ---------------------------------------------
CREATE TRIGGER trg_entries_validate_insert
BEFORE INSERT ON entries
BEGIN
    SELECT CASE
        WHEN NEW.application_date > (SELECT program_date FROM events WHERE event_id = NEW.event_id)
        THEN RAISE(ABORT, 'Дата заявки не может быть позже даты старта')
        WHEN (SELECT t.sport_id FROM teams t WHERE t.team_id = NEW.team_id) <>
             (SELECT d.sport_id
                FROM events e JOIN disciplines d ON d.discipline_id = e.discipline_id
               WHERE e.event_id = NEW.event_id)
        THEN RAISE(ABORT, 'Команда и вид программы относятся к разным видам спорта')
        WHEN (SELECT a.gender FROM athletes a WHERE a.athlete_id = NEW.athlete_id) <>
             (SELECT e.gender FROM events e WHERE e.event_id = NEW.event_id)
             AND (SELECT e.gender FROM events e WHERE e.event_id = NEW.event_id) <> 'MIX'
        THEN RAISE(ABORT, 'Пол спортсмена не соответствует категории вида программы')
        WHEN (SELECT t.gender FROM teams t WHERE t.team_id = NEW.team_id) <> 'MIX'
             AND (SELECT e.gender FROM events e WHERE e.event_id = NEW.event_id) <> 'MIX'
             AND (SELECT t.gender FROM teams t WHERE t.team_id = NEW.team_id) <>
                 (SELECT e.gender FROM events e WHERE e.event_id = NEW.event_id)
        THEN RAISE(ABORT, 'Пол команды не соответствует категории вида программы')
        WHEN NOT EXISTS (
            SELECT 1
              FROM team_members m JOIN events e ON e.event_id = NEW.event_id
             WHERE m.team_id = NEW.team_id
               AND m.athlete_id = NEW.athlete_id
               AND m.joined_on <= e.program_date
               AND (m.left_on IS NULL OR m.left_on >= e.program_date)
        )
        THEN RAISE(ABORT, 'Спортсмен не состоял в указанной команде на дату старта')
    END;
END;

CREATE TRIGGER trg_entries_validate_update
BEFORE UPDATE OF event_id, athlete_id, team_id, application_date ON entries
BEGIN
    SELECT CASE
        WHEN NEW.application_date > (SELECT program_date FROM events WHERE event_id = NEW.event_id)
        THEN RAISE(ABORT, 'Дата заявки не может быть позже даты старта')
        WHEN (SELECT t.sport_id FROM teams t WHERE t.team_id = NEW.team_id) <>
             (SELECT d.sport_id
                FROM events e JOIN disciplines d ON d.discipline_id = e.discipline_id
               WHERE e.event_id = NEW.event_id)
        THEN RAISE(ABORT, 'Команда и вид программы относятся к разным видам спорта')
        WHEN (SELECT a.gender FROM athletes a WHERE a.athlete_id = NEW.athlete_id) <>
             (SELECT e.gender FROM events e WHERE e.event_id = NEW.event_id)
             AND (SELECT e.gender FROM events e WHERE e.event_id = NEW.event_id) <> 'MIX'
        THEN RAISE(ABORT, 'Пол спортсмена не соответствует категории вида программы')
        WHEN (SELECT t.gender FROM teams t WHERE t.team_id = NEW.team_id) <> 'MIX'
             AND (SELECT e.gender FROM events e WHERE e.event_id = NEW.event_id) <> 'MIX'
             AND (SELECT t.gender FROM teams t WHERE t.team_id = NEW.team_id) <>
                 (SELECT e.gender FROM events e WHERE e.event_id = NEW.event_id)
        THEN RAISE(ABORT, 'Пол команды не соответствует категории вида программы')
        WHEN NOT EXISTS (
            SELECT 1
              FROM team_members m JOIN events e ON e.event_id = NEW.event_id
             WHERE m.team_id = NEW.team_id
               AND m.athlete_id = NEW.athlete_id
               AND m.joined_on <= e.program_date
               AND (m.left_on IS NULL OR m.left_on >= e.program_date)
        )
        THEN RAISE(ABORT, 'Спортсмен не состоял в указанной команде на дату старта')
    END;
END;

-- Нельзя снять уже заявленного участника после внесения результата.
CREATE TRIGGER trg_entries_prevent_withdraw_with_result
BEFORE UPDATE OF status ON entries
WHEN NEW.status = 'Снята'
     AND EXISTS (SELECT 1 FROM results r WHERE r.entry_id = NEW.entry_id)
BEGIN
    SELECT RAISE(ABORT, 'Нельзя снять заявку, по которой уже внесён результат');
END;

-- Проверка результата -------------------------------------------------------
CREATE TRIGGER trg_results_validate_insert
BEFORE INSERT ON results
BEGIN
    SELECT CASE
        WHEN (SELECT status FROM entries WHERE entry_id = NEW.entry_id) = 'Снята'
        THEN RAISE(ABORT, 'Нельзя внести результат для снятой заявки')
        WHEN NEW.penalty_points > 0
             AND (SELECT d.result_unit
                    FROM entries e
                    JOIN events ev ON ev.event_id = e.event_id
                    JOIN disciplines d ON d.discipline_id = ev.discipline_id
                   WHERE e.entry_id = NEW.entry_id) <> 'оч.'
        THEN RAISE(ABORT, 'Штрафные очки допустимы только для дисциплин с балльной оценкой')
    END;
END;

CREATE TRIGGER trg_results_validate_update
BEFORE UPDATE OF entry_id, penalty_points ON results
BEGIN
    SELECT CASE
        WHEN (SELECT status FROM entries WHERE entry_id = NEW.entry_id) = 'Снята'
        THEN RAISE(ABORT, 'Нельзя внести результат для снятой заявки')
        WHEN NEW.penalty_points > 0
             AND (SELECT d.result_unit
                    FROM entries e
                    JOIN events ev ON ev.event_id = e.event_id
                    JOIN disciplines d ON d.discipline_id = ev.discipline_id
                   WHERE e.entry_id = NEW.entry_id) <> 'оч.'
        THEN RAISE(ABORT, 'Штрафные очки допустимы только для дисциплин с балльной оценкой')
    END;
END;

-- Представления -------------------------------------------------------------
-- 1. Протокол вида программы с автоматическим расчётом места.
DROP VIEW IF EXISTS v_event_protocol;
CREATE VIEW v_event_protocol AS
WITH ranked AS (
    SELECT
        r.result_id,
        en.entry_id,
        en.event_id,
        ev.competition_id,
        c.title            AS competition_title,
        ev.discipline_id,
        d.discipline_name,
        d.result_type,
        d.result_unit,
        en.athlete_id,
        trim(a.last_name || ' ' || a.first_name || ' ' ||
             COALESCE(a.middle_name, '')) AS athlete_name,
        a.last_name,
        a.first_name,
        a.middle_name,
        en.team_id,
        t.team_name,
        en.bib_no,
        en.status           AS entry_status,
        r.result_value,
        r.penalty_points,
        CASE
            WHEN r.status = 'Засчитан' AND d.result_type = 'TIME'
                THEN r.result_value + r.penalty_points
            WHEN r.status = 'Засчитан'
                THEN r.result_value - r.penalty_points
            ELSE NULL
        END AS ranking_value,
        r.status            AS result_status,
        r.note,
        r.recorded_at,
        ev.round,
        ev.program_date,
        ev.gender
    FROM results r
    JOIN entries en ON en.entry_id = r.entry_id
    JOIN events ev ON ev.event_id = en.event_id
    JOIN competitions c ON c.competition_id = ev.competition_id
    JOIN disciplines d ON d.discipline_id = ev.discipline_id
    JOIN athletes a ON a.athlete_id = en.athlete_id
    JOIN teams t ON t.team_id = en.team_id
),
positioned AS (
    SELECT ranked.*,
           CASE
               WHEN result_status = 'Засчитан' THEN
                   RANK() OVER (
                       PARTITION BY event_id
                       ORDER BY
                           CASE WHEN result_status = 'Засчитан' THEN 0 ELSE 1 END,
                           CASE WHEN result_type = 'TIME' THEN ranking_value END ASC,
                           CASE WHEN result_type = 'SCORE' THEN ranking_value END DESC
                   )
           END AS place
    FROM ranked
)
SELECT * FROM positioned;

-- 2. Участники, ещё не получившие результат (для формы ввода).
DROP VIEW IF EXISTS v_entries_without_result;
CREATE VIEW v_entries_without_result AS
SELECT en.entry_id, en.event_id, ev.competition_id, c.title AS competition_title,
       ev.program_date, ev.round, d.discipline_name, d.result_type, d.result_unit,
       en.athlete_id, trim(a.last_name || ' ' || a.first_name || ' ' ||
                            COALESCE(a.middle_name, '')) AS athlete_name,
       a.last_name, a.first_name, a.middle_name,
       en.team_id, t.team_name, en.application_date, en.bib_no, en.status
FROM entries en
JOIN events ev ON ev.event_id = en.event_id
JOIN competitions c ON c.competition_id = ev.competition_id
JOIN disciplines d ON d.discipline_id = ev.discipline_id
JOIN athletes a ON a.athlete_id = en.athlete_id
JOIN teams t ON t.team_id = en.team_id
LEFT JOIN results r ON r.entry_id = en.entry_id
WHERE r.result_id IS NULL;

-- 3. Сводка по соревнованиям.
DROP VIEW IF EXISTS v_competition_summary;
CREATE VIEW v_competition_summary AS
SELECT
    c.competition_id,
    c.title,
    c.start_date,
    c.end_date,
    c.city,
    c.venue,
    c.level,
    c.status,
    c.organizer_id,
    o.short_name AS organizer_short_name,
    COUNT(DISTINCT ev.event_id) AS events_count,
    COUNT(DISTINCT en.entry_id) AS entries_count,
    COUNT(DISTINCT CASE WHEN r.status = 'Засчитан' THEN en.entry_id END) AS finished_count
FROM competitions c
JOIN organizations o ON o.organization_id = c.organizer_id
LEFT JOIN events ev ON ev.competition_id = c.competition_id
LEFT JOIN entries en ON en.event_id = ev.event_id
LEFT JOIN results r ON r.entry_id = en.entry_id
GROUP BY c.competition_id;

-- 4. Условный медальный зачёт: 3 очка за 1-е место, 2 — за 2-е, 1 — за 3-е.
DROP VIEW IF EXISTS v_team_standings;
CREATE VIEW v_team_standings AS
SELECT
    competition_id,
    competition_title,
    team_id,
    team_name,
    SUM(CASE WHEN place = 1 THEN 1 ELSE 0 END) AS gold,
    SUM(CASE WHEN place = 2 THEN 1 ELSE 0 END) AS silver,
    SUM(CASE WHEN place = 3 THEN 1 ELSE 0 END) AS bronze,
    SUM(CASE place WHEN 1 THEN 3 WHEN 2 THEN 2 WHEN 3 THEN 1 ELSE 0 END) AS points
FROM v_event_protocol
WHERE place BETWEEN 1 AND 3
GROUP BY competition_id, competition_title, team_id, team_name;

-- 5. Статистика спортсменов по завершённым видам программы.
DROP VIEW IF EXISTS v_athlete_stats;
CREATE VIEW v_athlete_stats AS
WITH entries_count AS (
    SELECT athlete_id, COUNT(*) AS starts_count
    FROM entries
    GROUP BY athlete_id
),
protocol_stats AS (
    SELECT athlete_id,
           COUNT(*) FILTER (WHERE result_status = 'Засчитан') AS finishes_count,
           COUNT(*) FILTER (WHERE place = 1) AS wins_count,
           COUNT(*) FILTER (WHERE place BETWEEN 1 AND 3) AS top3_count,
           ROUND(AVG(CASE WHEN result_status = 'Засчитан' THEN place END), 2) AS avg_place
    FROM v_event_protocol
    GROUP BY athlete_id
)
SELECT a.athlete_id, a.last_name, a.first_name, a.middle_name, a.gender,
       COALESCE(ec.starts_count, 0) AS starts_count,
       COALESCE(ps.finishes_count, 0) AS finishes_count,
       COALESCE(ps.wins_count, 0) AS wins_count,
       COALESCE(ps.top3_count, 0) AS top3_count,
       ps.avg_place
FROM athletes a
LEFT JOIN entries_count ec ON ec.athlete_id = a.athlete_id
LEFT JOIN protocol_stats ps ON ps.athlete_id = a.athlete_id;

-- 6. Календарь видов программы с числом заявок и результатов.
DROP VIEW IF EXISTS v_event_schedule;
CREATE VIEW v_event_schedule AS
SELECT
    ev.event_id,
    ev.competition_id,
    c.title AS competition_title,
    ev.program_date,
    ev.round,
    ev.gender,
    ev.start_time,
    ev.status,
    ev.discipline_id,
    d.discipline_name,
    d.result_type,
    d.result_unit,
    s.sport_id,
    s.sport_name,
    COUNT(DISTINCT en.entry_id) AS entries_count,
    COUNT(DISTINCT CASE WHEN r.status = 'Засчитан' THEN en.entry_id END) AS finished_count
FROM events ev
JOIN competitions c ON c.competition_id = ev.competition_id
JOIN disciplines d ON d.discipline_id = ev.discipline_id
JOIN sports s ON s.sport_id = d.sport_id
LEFT JOIN entries en ON en.event_id = ev.event_id
LEFT JOIN results r ON r.entry_id = en.entry_id
GROUP BY ev.event_id;

-- 7. Актуальные составы команд.
DROP VIEW IF EXISTS v_active_rosters;
CREATE VIEW v_active_rosters AS
SELECT m.team_id, t.team_name, t.sport_id, m.athlete_id,
       trim(a.last_name || ' ' || a.first_name || ' ' ||
            COALESCE(a.middle_name, '')) AS athlete_name,
       a.gender, m.joined_on, m.left_on, m.member_role
FROM team_members m
JOIN teams t ON t.team_id = m.team_id
JOIN athletes a ON a.athlete_id = m.athlete_id
WHERE m.left_on IS NULL OR m.left_on >= date('now');
