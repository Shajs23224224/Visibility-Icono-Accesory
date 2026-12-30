using System;
using Microsoft.Data.Sqlite;

namespace AccessoryVisibilityFix
{
    /// <summary>Base SQLite propia; no toca tshock.sqlite.</summary>
    public sealed class VisibilityStore : IDisposable
    {
        private const string Schema = @"
CREATE TABLE IF NOT EXISTS visibility (
    uuid        TEXT    NOT NULL,
    account_id  INTEGER NOT NULL DEFAULT 0,
    loadout     INTEGER NOT NULL CHECK (loadout BETWEEN 0 AND 2),
    mask        INTEGER NOT NULL CHECK (mask BETWEEN 0 AND 1023),
    updated_utc TEXT    NOT NULL,
    PRIMARY KEY (uuid, account_id, loadout)
);";

        private readonly SqliteConnection _db;

        public VisibilityStore(string path)
        {
            var builder = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false };
            _db = new SqliteConnection(builder.ToString());
            _db.Open();
            Execute("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=2000;");
            Execute(Schema);
        }

        public ushort?[] Load(string uuid, int accountId)
        {
            var masks = new ushort?[VisibilitySession.LoadoutCount];
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT loadout, mask FROM visibility WHERE uuid = $u AND account_id = $a;";
            cmd.Parameters.AddWithValue("$u", uuid);
            cmd.Parameters.AddWithValue("$a", accountId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                masks[reader.GetInt32(0)] = (ushort)reader.GetInt32(1);
            return masks;
        }

        public void Save(string uuid, int accountId, int loadout, ushort mask)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = @"
INSERT INTO visibility (uuid, account_id, loadout, mask, updated_utc)
VALUES ($u, $a, $l, $m, $t)
ON CONFLICT (uuid, account_id, loadout)
DO UPDATE SET mask = excluded.mask, updated_utc = excluded.updated_utc;";
            cmd.Parameters.AddWithValue("$u", uuid);
            cmd.Parameters.AddWithValue("$a", accountId);
            cmd.Parameters.AddWithValue("$l", loadout);
            cmd.Parameters.AddWithValue("$m", (int)mask);
            cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
            cmd.ExecuteNonQuery();
        }

        private void Execute(string sql)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }

        public void Dispose() => _db.Dispose();
    }
}
