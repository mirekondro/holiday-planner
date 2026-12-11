-- Illness before or during approved holiday (issue #38, Ferieloven §§ 12–13).
-- One row per registered sick period; the days below it say which holiday days were replaced.
CREATE TABLE holiday_obstacle (
    id                     uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    employee_id            uuid NOT NULL REFERENCES employee (id),
    holiday_request_id     uuid NOT NULL REFERENCES request (id),
    kind                   text NOT NULL CHECK (kind IN ('IllBeforeStart', 'IllDuring')),
    sick_from              date NOT NULL,
    sick_to                date NOT NULL,
    documentation_received boolean NOT NULL,
    week6_special_case     boolean NOT NULL DEFAULT false,
    returned_hours         numeric(8, 2) NOT NULL,
    note                   text NULL,
    registered_by          uuid NULL,
    created_at             timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_holiday_obstacle_dates CHECK (sick_to >= sick_from)
);

CREATE INDEX ix_holiday_obstacle_employee ON holiday_obstacle (employee_id);
CREATE INDEX ix_holiday_obstacle_holiday ON holiday_obstacle (holiday_request_id);

-- Every holiday working day of the sick period. replaced = false: one of the 5 waiting days of that holiday year.
CREATE TABLE holiday_obstacle_day (
    obstacle_id uuid          NOT NULL REFERENCES holiday_obstacle (id),
    day         date          NOT NULL,
    hours       numeric(8, 2) NOT NULL,
    replaced    boolean       NOT NULL,
    PRIMARY KEY (obstacle_id, day)
);

-- The 'ObstacleReturn' ledger entries point to the registration that created them.
ALTER TABLE ledger_entry
    ADD COLUMN obstacle_id uuid NULL REFERENCES holiday_obstacle (id);
