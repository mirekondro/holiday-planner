CREATE TABLE rule_parameter (
                                id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                name       text NOT NULL,
                                value      numeric(10, 2) NOT NULL,
                                valid_from date NOT NULL,
                                created_by uuid NULL,
                                created_at timestamptz NOT NULL DEFAULT now(),
                                CONSTRAINT ux_rule_parameter_name_valid_from UNIQUE (name, valid_from)
);