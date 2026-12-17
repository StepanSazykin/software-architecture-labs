BEGIN;

INSERT INTO counterparty(id, external_ref, legal_name) VALUES
    (101, 'GD-DEMO-A', 'Учебный контрагент A'),
    (102, 'GD-DEMO-B', 'Учебный контрагент B'),
    (103, 'GD-DEMO-C', 'Учебный контрагент C');
INSERT INTO lease_request(id, request_number) VALUES (10, 'DEMO-10'), (20, 'DEMO-20');
INSERT INTO request_participant(id, request_id, counterparty_id, role) VALUES
    (1001, 10, 101, 'Supplier'),
    (1002, 10, 102, 'Guarantor'),
    (2002, 20, 102, 'Supplier'),
    (1003, 10, 103, 'Supplier');
INSERT INTO scoring_card(id, counterparty_id, status, created_at) VALUES
    (501, 101, 'Completed', now() - interval '100 days'),
    (503, 103, 'Completed', now() - interval '100 days');
INSERT INTO scoring_result(scoring_id, completed_on, decision) VALUES
    (501, (now() AT TIME ZONE 'UTC')::date - 90, 'Approved'),
    (503, (now() AT TIME ZONE 'UTC')::date - 91, 'Approved');

COMMIT;
