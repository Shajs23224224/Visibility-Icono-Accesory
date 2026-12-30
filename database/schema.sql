CREATE TABLE IF NOT EXISTS visibility (
    uuid        TEXT    NOT NULL,
    account_id  INTEGER NOT NULL DEFAULT 0,
    loadout     INTEGER NOT NULL CHECK (loadout BETWEEN 0 AND 2),
    mask        INTEGER NOT NULL CHECK (mask BETWEEN 0 AND 1023),
    updated_utc TEXT    NOT NULL,
    PRIMARY KEY (uuid, account_id, loadout)
);
