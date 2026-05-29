namespace OticaSaas.Api.Common;

using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;
using System.Text;
using System.Text.RegularExpressions;

public static class DomainAndEmailGenerator
{
    public static string ToDomainSlug(string value)
    {
        var s = StringNormalization.RemoveDiacritics(value ?? string.Empty)
            .Trim()
            .ToLowerInvariant();

        s = Regex.Replace(s, "[^a-z0-9]+", "-");
        s = Regex.Replace(s, "-+", "-").Trim('-');

        if (string.IsNullOrWhiteSpace(s))
        {
            s = "empresa";
        }

        if (s.Length > 80) s = s.Substring(0, 80).Trim('-');
        return s;
    }

    public static string ToEmailLocalPart(string value)
    {
        var s = StringNormalization.RemoveDiacritics(value ?? string.Empty)
            .Trim()
            .ToLowerInvariant();

        s = Regex.Replace(s, "[^a-z0-9]+", "-");
        s = Regex.Replace(s, "-+", "-").Trim('-');
        return s;
    }

    public static string FirstSurnameFromFullLastName(string fullLastName)
    {
        var parts = (fullLastName ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Length == 0 ? string.Empty : parts[0];
    }

    public static async Task<string> EnsureUniqueDomainSlugAsync(AppDbContext db, string desiredSlug, CancellationToken cancellationToken)
    {
        var baseSlug = ToDomainSlug(desiredSlug);
        var slug = baseSlug;
        var suffix = 1;

        while (true)
        {
            var exists = await db.Tenants
                .AsNoTracking()
                .AnyAsync(x => x.DomainSlug != null && x.DomainSlug.ToLower() == slug.ToLower(), cancellationToken);

            if (!exists) return slug;

            suffix += 1;
            slug = (baseSlug.Length > 72 ? baseSlug.Substring(0, 72).Trim('-') : baseSlug) + "-" + suffix;
            if (slug.Length > 80) slug = slug.Substring(0, 80).Trim('-');
        }
    }

    public static string BuildInternalEmailDomain(string slug, string baseDomain)
    {
        slug = ToDomainSlug(slug);
        baseDomain = (baseDomain ?? string.Empty).Trim().Trim('.').ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(baseDomain)) baseDomain = "seusistema.com";
        return $"{slug}.{baseDomain}";
    }

    public static async Task<string> EnsureUniqueInternalEmailAsync(AppDbContext db, Guid tenantId, string desiredEmail, CancellationToken cancellationToken)
    {
        var email = StringNormalization.NormalizeEmail(desiredEmail);
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("E-mail interno inválido.");

        var at = email.IndexOf('@');
        if (at <= 0 || at == email.Length - 1) throw new ArgumentException("E-mail interno inválido.");

        var local = email.Substring(0, at);
        var domain = email.Substring(at + 1);

        var baseLocal = local;
        var suffix = 1;

        while (true)
        {
            var current = suffix == 1 ? baseLocal : baseLocal + suffix;
            var candidate = current + "@" + domain;

            var exists = await db.Users
                .AsNoTracking()
                .AnyAsync(x => x.DeletedAt == null && x.TenantId == tenantId && x.Email.ToLower() == candidate.ToLower(), cancellationToken);

            if (!exists) return candidate;
            suffix += 1;
            if (suffix > 50) throw new InvalidOperationException("Não foi possível gerar um e-mail interno único.");
        }
    }

    public static string BuildInternalEmail(string firstName, string fullLastName, string internalEmailDomain)
    {
        var first = ToEmailLocalPart(firstName);
        var surname = ToEmailLocalPart(FirstSurnameFromFullLastName(fullLastName));

        if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(surname))
        {
            throw new ArgumentException("Nome inválido para gerar e-mail interno.");
        }

        return $"{first}.{surname}@{internalEmailDomain}";
    }
}
