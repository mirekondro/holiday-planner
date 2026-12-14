-- Employer cancellation of approved holiday (issue #39).
-- A cancellation is a request row of type 'Cancellation' linked to the holiday it takes back
-- (related_request_id). These columns mark the ones the employer made and record the employee's loss.
ALTER TABLE request
    ADD COLUMN initiated_by_employer boolean NOT NULL DEFAULT false,
    ADD COLUMN loss_note text NULL;

ALTER TABLE request
    ADD CONSTRAINT ck_request_employer_cancellation CHECK (NOT initiated_by_employer OR type = 'Cancellation');

-- A holiday can be cancelled at most once.
CREATE UNIQUE INDEX ux_request_one_approved_cancellation
    ON request (related_request_id)
    WHERE type = 'Cancellation' AND status = 'Approved';
