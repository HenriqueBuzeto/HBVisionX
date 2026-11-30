using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security;

// SQL-owned security tables; all updates run on the caller's EF transaction.
// Encryption key is supplied by deployment secret storage, never source control.
public sealed class StaffMfaService(AppDbContext db, IConfiguration configuration)
{
    private byte[] Key()
    {
        var value = configuration["Security:MfaEncryptionKey"];
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("MFA encryption key not configured.");
        var key = Convert.FromBase64String(value);
        if (key.Length != 32) throw new InvalidOperationException("MFA encryption key must be 32 bytes.");
        return key;
    }

    private static byte[] Aad(Guid tenant, Guid user) => Encoding.UTF8.GetBytes($"{tenant:D}/{user:D}");
    private string Encrypt(Guid tenant, Guid user, string secret)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plain = Encoding.UTF8.GetBytes(secret);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(Key(), 16);
        aes.Encrypt(nonce, plain, cipher, tag, Aad(tenant, user));
        return Convert.ToBase64String(nonce.Concat(tag).Concat(cipher).ToArray());
    }

    private string Decrypt(MfaState state)
    {
        var bytes = Convert.FromBase64String(state.EncryptedSecret);
        var plain = new byte[bytes.Length - 28];
        using var aes = new AesGcm(Key(), 16);
        aes.Decrypt(bytes.AsSpan(0,12), bytes.AsSpan(28), bytes.AsSpan(12,16), plain, Aad(state.TenantId, state.UserId));
        return Encoding.UTF8.GetString(plain);
    }

    public sealed class MfaState
    {
        public Guid TenantId { get; set; }
        public Guid UserId { get; set; }
        public string EncryptedSecret { get; set; } = "";
        public DateTimeOffset EnrolledAt { get; set; }
        public DateTimeOffset? ConfirmedAt { get; set; }
        public DateTimeOffset? ChallengeExpiresAt { get; set; }
        public DateTimeOffset? LockedUntil { get; set; }
        public long LastUsedStep { get; set; }
    }

    public async Task<string?> BeginEnrollmentAsync(User user, CancellationToken ct)
    {
        var secret = TotpService.GenerateSecret();
        var encrypted = Encrypt(user.TenantId,user.Id,secret);
        var now = DateTimeOffset.UtcNow;
        var changed = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO staff_mfa_credentials (tenant_id,user_id,encrypted_secret,enrolled_at)
            VALUES ({user.TenantId},{user.Id},{encrypted},{now})
            ON CONFLICT (tenant_id,user_id) DO UPDATE SET encrypted_secret=EXCLUDED.encrypted_secret,enrolled_at=EXCLUDED.enrolled_at
            WHERE staff_mfa_credentials.confirmed_at IS NULL AND
                  (staff_mfa_credentials.locked_until IS NULL OR staff_mfa_credentials.locked_until <= {now})
            """,ct);
        return changed == 1 ? secret : null;
    }

    private async Task<MfaState?> LockUserAsync(Guid tenant, Guid user, CancellationToken ct)
    {
        var rows = await db.Database.SqlQuery<MfaState>($"""
            SELECT tenant_id AS "TenantId",user_id AS "UserId",encrypted_secret AS "EncryptedSecret",
                   enrolled_at AS "EnrolledAt",confirmed_at AS "ConfirmedAt",challenge_expires_at AS "ChallengeExpiresAt",
                   locked_until AS "LockedUntil",last_used_step AS "LastUsedStep"
            FROM staff_mfa_credentials WHERE tenant_id={tenant} AND user_id={user} FOR UPDATE
            """).ToListAsync(ct);
        return rows.SingleOrDefault();
    }

    private Task<int> FailAsync(MfaState state, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE staff_mfa_credentials
            SET failed_attempts=CASE WHEN locked_until <= now() THEN 1 ELSE failed_attempts+1 END,
                locked_until=CASE WHEN (CASE WHEN locked_until <= now() THEN 1 ELSE failed_attempts+1 END) >= 5
                                  THEN now()+interval '15 minutes' ELSE NULL END
            WHERE tenant_id={state.TenantId} AND user_id={state.UserId}
            """,ct);

    public async Task<bool> ConfirmEnrollmentAsync(User user, string code, CancellationToken ct)
    {
        var state = await LockUserAsync(user.TenantId,user.Id,ct);
        var now = DateTimeOffset.UtcNow;
        if (state == null || state.ConfirmedAt.HasValue || state.EnrolledAt.AddMinutes(10) <= now || state.LockedUntil > now) return false;
        var step = TotpService.MatchStep(Decrypt(state),code,now);
        if (!step.HasValue || step.Value <= state.LastUsedStep) { await FailAsync(state,ct); return false; }
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE staff_mfa_credentials SET confirmed_at={now},last_used_step={step.Value},failed_attempts=0,locked_until=NULL
            WHERE tenant_id={state.TenantId} AND user_id={state.UserId}
            """,ct);
        return true;
    }

    public async Task<string?> ChallengeAsync(User user, CancellationToken ct)
    {
        var token = JwtTokenService.CreateRefreshToken();
        var hash = JwtTokenService.HashRefreshToken(token);
        var now = DateTimeOffset.UtcNow;
        var changed = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE staff_mfa_credentials SET challenge_hash={hash},challenge_expires_at={now.AddMinutes(5)}
            WHERE tenant_id={user.TenantId} AND user_id={user.Id} AND confirmed_at IS NOT NULL
                  AND (locked_until IS NULL OR locked_until <= {now})
            """,ct);
        return changed == 1 ? token : null;
    }

    public async Task<MfaState?> VerifyChallengeAsync(string token, string code, CancellationToken ct)
    {
        var hash = JwtTokenService.HashRefreshToken(token);
        var rows = await db.Database.SqlQuery<MfaState>($"""
            SELECT tenant_id AS "TenantId",user_id AS "UserId",encrypted_secret AS "EncryptedSecret",
                   enrolled_at AS "EnrolledAt",confirmed_at AS "ConfirmedAt",challenge_expires_at AS "ChallengeExpiresAt",
                   locked_until AS "LockedUntil",last_used_step AS "LastUsedStep"
            FROM staff_mfa_credentials WHERE challenge_hash={hash} FOR UPDATE
            """).ToListAsync(ct);
        var state = rows.SingleOrDefault();
        var now = DateTimeOffset.UtcNow;
        if (state == null || !state.ConfirmedAt.HasValue || state.ChallengeExpiresAt <= now || state.LockedUntil > now) return null;
        var step = TotpService.MatchStep(Decrypt(state),code,now);
        if (!step.HasValue || step.Value <= state.LastUsedStep) { await FailAsync(state,ct); return null; }
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE staff_mfa_credentials SET challenge_hash=NULL,challenge_expires_at=NULL,last_used_step={step.Value},failed_attempts=0,locked_until=NULL
            WHERE tenant_id={state.TenantId} AND user_id={state.UserId}
            """,ct);
        return state;
    }

    public Task<bool> IsVerifiedSessionAsync(RefreshToken token,CancellationToken ct) =>
        db.Database.SqlQuery<bool>($"""
            SELECT EXISTS(SELECT 1 FROM staff_mfa_sessions WHERE tenant_id={token.TenantId}
            AND user_id={token.UserId} AND refresh_token_id={token.Id}) AS "Value"
            """).SingleAsync(ct);

    public Task<int> MarkVerifiedAsync(RefreshToken token,CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO staff_mfa_sessions (tenant_id,user_id,refresh_token_id)
            VALUES ({token.TenantId},{token.UserId},{token.Id})
            """,ct);
}
