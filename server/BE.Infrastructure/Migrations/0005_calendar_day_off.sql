-- Public holidays and company days off. Nobody works on these days, so they never cost holiday.
CREATE TABLE calendar_day_off (
    id   uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    day  date NOT NULL UNIQUE,
    name text NOT NULL CHECK (length(name) BETWEEN 1 AND 100),
    type text NOT NULL CHECK (type IN ('PublicHoliday', 'CompanyDayOff'))
);
