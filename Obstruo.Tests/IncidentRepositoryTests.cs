using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Obstruo.Service.Data;
using Xunit;

namespace Obstruo.Tests;

/// <summary>
/// Incident reference format and title, plus the repeat-lookup and retention
/// rules, which run against an in-memory SQLite database.
/// </summary>
public class IncidentRepositoryTests
{
    [Theory]
    [InlineData(1, "INC-0001")]
    [InlineData(7, "INC-0007")]
    [InlineData(42, "INC-0042")]
    [InlineData(12345, "INC-12345")]   // grows past the 4-digit pad
    public void FormatRef_PadsToFourDigits(long id, string expected)
        => Assert.Equal(expected, IncidentRepository.FormatRef(id));

    [Fact]
    public void BuildBypassTitle_IncludesDomain()
        => Assert.Equal(
            "Bypass attempt blocked: protonvpn.com",
            IncidentRepository.BuildBypassTitle("protonvpn.com"));

    private static readonly DateTime _t0 = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static SqliteConnection OpenDb()
    {
        SQLitePCL.Batteries_V2.Init();
        var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        Scalar(conn, """
            CREATE TABLE Incidents (
                id INTEGER PRIMARY KEY AUTOINCREMENT, incident_ref TEXT NOT NULL UNIQUE,
                opened_at TEXT NOT NULL, closed_at TEXT, state TEXT NOT NULL DEFAULT 'Open',
                severity TEXT NOT NULL, title TEXT NOT NULL, device_name TEXT NOT NULL, mitre TEXT);
            CREATE TABLE BlockedEvents (
                id INTEGER PRIMARY KEY AUTOINCREMENT, timestamp TEXT NOT NULL, incident_id INTEGER);
            """);
        return conn;
    }

    private static long Scalar(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar() is long n ? n : 0;
    }

    private static long Open(SqliteConnection conn, DateTime at, string domain = "nordvpn.com", string device = "PC")
    {
        var repo = new IncidentRepository(null!, NullLogger<IncidentRepository>.Instance);
        using var tx = conn.BeginTransaction();
        var id = repo.OpenOrReuse(conn, tx, at, "High", IncidentRepository.BuildBypassTitle(domain), device, null);
        tx.Commit();
        return id;
    }

    [Fact]
    public void RepeatedLookups_ShareOneIncidentWithinTheHour()
    {
        using var conn = OpenDb();
        var first = Open(conn, _t0);
        for (int i = 1; i < 60; i++)
            Assert.Equal(first, Open(conn, _t0.AddMinutes(i)));
        Assert.Equal(1, Scalar(conn, "SELECT COUNT(*) FROM Incidents;"));
    }

    [Fact]
    public void LaterAttempt_OtherSite_OrOtherDevice_OpensItsOwnIncident()
    {
        using var conn = OpenDb();
        var ids = new[]
        {
            Open(conn, _t0),
            Open(conn, _t0.AddMinutes(61)),
            Open(conn, _t0, domain: "mullvad.net"),
            Open(conn, _t0, device: "Tablet"),
        };
        Assert.Equal(4, ids.Distinct().Count());
    }

    [Fact]
    public void DeleteExpired_RemovesOldIncidents_ButKeepsRecentAndStillLinkedOnes()
    {
        using var conn = OpenDb();
        Open(conn, _t0);                                       // old, no events left
        var linked = Open(conn, _t0.AddMinutes(1), "hola.org"); // old, event still kept
        var recent = Open(conn, _t0.AddDays(2), "hide.me");
        Scalar(conn, $"INSERT INTO BlockedEvents (timestamp, incident_id) VALUES ('x', {linked}), ('x', NULL);");

        Assert.Equal(1, IncidentRepository.DeleteExpired(conn, _t0.AddDays(1)));
        Assert.Equal(2, Scalar(conn, $"SELECT COUNT(*) FROM Incidents WHERE id IN ({linked}, {recent});"));
    }
}
