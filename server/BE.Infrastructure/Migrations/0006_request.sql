CREATE TABLE request (
                         id                 uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                         employee_id        uuid NOT NULL REFERENCES employee (id),
                         type               text NOT NULL CHECK (type IN ('Holiday', 'Cancellation', 'Transfer')),
                         account            text NOT NULL CHECK (account IN ('Weeks1to5', 'Week6')),
                         start_date         date NULL,
                         end_date           date NULL,
                         hours              numeric(8, 2) NOT NULL,
                         is_main_holiday    boolean NOT NULL DEFAULT false,
                         earning_year       int NULL,
                         related_request_id uuid NULL REFERENCES request (id),
                         status             text NOT NULL CHECK (status IN ('Pending', 'Approved', 'Declined', 'Withdrawn')),
                         created_at         timestamptz NOT NULL DEFAULT now(),
                         decided_by         uuid NULL,
                         decided_at         timestamptz NULL,
                         comment            text NULL,
                         CONSTRAINT ck_request_dates CHECK (start_date IS NULL OR end_date >= start_date)
);

CREATE INDEX ix_request_employee ON request (employee_id, start_date);
CREATE INDEX ix_request_status ON request (status);

ALTER TABLE ledger_entry
    ADD CONSTRAINT fk_ledger_entry_request FOREIGN KEY (request_id) REFERENCES request (id);