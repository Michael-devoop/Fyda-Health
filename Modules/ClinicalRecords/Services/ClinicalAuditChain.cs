using System.Security.Cryptography;
using System.Text;
using FydaHealth.Api.Modules.ClinicalRecords.Models;

namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

/// <summary>
/// Deterministic SHA-256 helpers for the append-only clinical entry and audit hash
/// chains. The same formulas are used when an entry is appended and when the chain is
/// verified after a restart.
/// </summary>
public static class ClinicalAuditChain
{
    public static string AuditHash(AuditLog item) =>
        Hash(string.Join("|", item.AuditId, item.Actor, item.Action, item.Resource,
            FormatTimestamp(item.Timestamp), item.IP, item.Result, item.PrevHash));

    public static string EntryHash(ClinicalEntry item) =>
        Hash(string.Join("|", item.EntryId, item.EncounterId, item.Type, item.Content,
            item.DiagnosisCode, item.DiagnosisDescription, string.Join(",", item.Allergies),
            string.Join(",", item.Procedures), item.AuthorId, item.FacilityId,
            FormatTimestamp(item.CreatedAt), item.PrevHash));

    public static bool Verify(IReadOnlyList<AuditLog> orderedLogs)
    {
        var previous = string.Empty;
        foreach (var audit in orderedLogs.OrderBy(item => item.Sequence))
        {
            if (!string.Equals(audit.PrevHash, previous, StringComparison.Ordinal) ||
                !string.Equals(audit.Hash, AuditHash(audit), StringComparison.Ordinal))
            {
                return false;
            }

            previous = audit.Hash;
        }

        return true;
    }

    public static DateTimeOffset TruncateToMicroseconds(DateTimeOffset value)
    {
        var utcTicks = value.UtcTicks;
        return new DateTimeOffset(utcTicks - utcTicks % 10, TimeSpan.Zero);
    }

    public static string FormatTimestamp(DateTimeOffset value) =>
        TruncateToMicroseconds(value).ToString("O");

    public static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public static string HashBytes(byte[] value) =>
        Convert.ToHexString(SHA256.HashData(value));
}
