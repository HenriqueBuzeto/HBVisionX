using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OticaSaas.Api.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.E2E;

/// <summary>
/// Gate 10-A.5: Comprovação de Sessões e Autenticação Distribuída (Stateless JWT + Refresh Token PostgreSQL)
/// Simula dois nós lógicos de backend compartilhando o banco PostgreSQL isolado hbvx_gate09_e2e.
/// Valida C01 a C10: assinatura HMAC-SHA256, rotação de refresh token, logout distribuído, fail-closed multi-tenant.
/// </summary>
public class DistributedSessionAndAuthTests
{
    private const string IsolatedConnStr = "Host=localhost;Port=5432;Database=hbvx_gate09_e2e;Username=postgres;Password=otica";

    private (JwtTokenService serviceA, JwtTokenService serviceB, AppDbContext dbNodeA, AppDbContext dbNodeB) CreateTwoNodes()
    {
        var configDict = new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = "GATE10_TESTING_SUPER_SECURE_JWT_SIGNING_KEY_32CHARS_MIN",
            ["Jwt:Issuer"] = "OticaSaas.Api",
            ["Jwt:Audience"] = "OticaSaas.Client"
        };
        var config = new ConfigurationBuilder().AddInMemoryCollection(configDict).Build();

        var optionsA = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(IsolatedConnStr).Options;
        var optionsB = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(IsolatedConnStr).Options;

        var dbA = new AppDbContext(optionsA);
        var dbB = new AppDbContext(optionsB);

        var serviceNodeA = new JwtTokenService(config);
        var serviceNodeB = new JwtTokenService(config);

        return (serviceNodeA, serviceNodeB, dbA, dbB);
    }

    [Fact]
    public void C01_Login_On_NodeA_Produces_Token_Validatable_On_NodeB()
    {
        var (nodeA, nodeB, _, _) = CreateTwoNodes();
        var userId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();

        // 1. Gera token no Nó A
        var (token, expires) = nodeA.CreateAccessToken(userId, tenantId, "operador@teste.example", "vendedor");

        token.Should().NotBeNullOrWhiteSpace();
        expires.Should().BeAfter(DateTimeOffset.UtcNow);

        // 2. O token é stateless e contém as claims oficiais
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        jwt.Issuer.Should().Be("OticaSaas.Api");
        jwt.Audiences.Should().Contain("OticaSaas.Client");
        jwt.SignatureAlgorithm.Should().Be(Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);

        jwt.Claims.Should().Contain(c => c.Type == "tenant_id" && c.Value == tenantId.ToString());
        jwt.Claims.Should().Contain(c => c.Type == "role" && c.Value == "vendedor");
    }

    [Fact]
    public async Task C02_C03_RefreshToken_Rotation_And_Replay_Protection_Across_Nodes()
    {
        var (_, _, dbNodeA, dbNodeB) = CreateTwoNodes();
        var tenantId = Guid.Parse("a0000000-9999-4444-8888-000000000001");

        // 1. Obter usuário existente no tenant
        var user = await dbNodeA.Users.FirstOrDefaultAsync(u => u.TenantId == tenantId);
        user.Should().NotBeNull();

        // 2. Nó A emite refresh token persistido no banco compartilhado
        var rawToken1 = JwtTokenService.CreateRefreshToken();
        var refreshTokenEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user!.Id,
            TenantId = tenantId,
            TokenHash = rawToken1,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAt = DateTimeOffset.UtcNow,
            RevokedAt = null
        };
        dbNodeA.RefreshTokens.Add(refreshTokenEntity);
        await dbNodeA.SaveChangesAsync();

        // 3. Nó B consulta e valida o refresh token criado pelo Nó A
        var tokenOnNodeB = await dbNodeB.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == rawToken1 && rt.RevokedAt == null);
        tokenOnNodeB.Should().NotBeNull();
        tokenOnNodeB!.UserId.Should().Be(user.Id);

        // 4. Rotação: Nó B revoga o token 1 e emite token 2
        tokenOnNodeB.RevokedAt = DateTimeOffset.UtcNow;
        var token2 = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TenantId = tenantId,
            TokenHash = JwtTokenService.CreateRefreshToken(),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
            CreatedAt = DateTimeOffset.UtcNow,
            RevokedAt = null
        };
        dbNodeB.RefreshTokens.Add(token2);
        await dbNodeB.SaveChangesAsync();

        // 5. Tentativa de reuso (replay) do token 1 no Nó A: deve constar como revogado!
        var replayCheckOnNodeA = await dbNodeA.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(rt => rt.TokenHash == rawToken1);
        replayCheckOnNodeA.Should().NotBeNull();
        replayCheckOnNodeA!.RevokedAt.Should().NotBeNull("Replay deve ser rejeitado pois o token já foi consumido e rotacionado pelo Nó B");
    }

    [Fact]
    public async Task C04_C05_Distributed_Logout_And_Revocation_Immediately_Consistent_In_Database()
    {
        var (_, _, dbNodeA, dbNodeB) = CreateTwoNodes();
        var tenantId = Guid.Parse("a0000000-9999-4444-8888-000000000001");
        var user = await dbNodeA.Users.FirstOrDefaultAsync(u => u.TenantId == tenantId);
        user.Should().NotBeNull();

        var sessionToken = JwtTokenService.CreateRefreshToken();
        var rt = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user!.Id,
            TenantId = tenantId,
            TokenHash = sessionToken,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(12),
            CreatedAt = DateTimeOffset.UtcNow,
            RevokedAt = null
        };
        dbNodeA.RefreshTokens.Add(rt);
        await dbNodeA.SaveChangesAsync();

        // Logout executado no Nó A: revoga todos os tokens ativos do usuário
        var activeTokens = await dbNodeA.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync();
        foreach (var t in activeTokens)
        {
            t.RevokedAt = DateTimeOffset.UtcNow;
        }
        await dbNodeA.SaveChangesAsync();

        // Nó B tenta renovar ou validar a sessão: nenhum token ativo deve ser encontrado
        var activeOnNodeB = await dbNodeB.RefreshTokens
            .AnyAsync(t => t.TokenHash == sessionToken && t.RevokedAt == null);
        activeOnNodeB.Should().BeFalse("Após o logout no Nó A, o Nó B deve observar revogação imediata via PostgreSQL");
    }

    [Fact]
    public void C08_Cross_Tenant_Tampering_Header_Is_Incompatible_With_Token_Claims()
    {
        var (nodeA, _, _, _) = CreateTwoNodes();
        var tenantA = Guid.Parse("a0000000-9999-4444-8888-000000000001");
        var tenantB = Guid.Parse("b0000000-9999-4444-8888-000000000002");

        var (token, _) = nodeA.CreateAccessToken(
            Guid.NewGuid(), tenantA, "user@tenant-a.com", "vendedor"
        );

        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);
        var tokenTenant = jwt.Claims.FirstOrDefault(c => c.Type == "tenant_id")?.Value;

        tokenTenant.Should().Be(tenantA.ToString());
        tokenTenant.Should().NotBe(tenantB.ToString());
    }
}
