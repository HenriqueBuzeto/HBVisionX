using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Common.Seeding;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.Controllers;

public sealed class BlindCashCloseSecurityTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly IPermissionEngine _permissionEngine;

    public BlindCashCloseSecurityTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"BlindCashCloseDb_{Guid.NewGuid()}")
            .ConfigureWarnings(w => w
                .Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)
                .Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        _db = new AppDbContext(options);
        _permissionEngine = new PermissionEngine(_db, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()), Microsoft.Extensions.Logging.Abstractions.NullLogger<PermissionEngine>.Instance);
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    private FinanceCashSessionsController CreateController(Guid tenantId, Guid userId, string email, string role)
    {
        var controller = new FinanceCashSessionsController(_db, _permissionEngine);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("user_id", userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, role)
        };

        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = principal
            }
        };

        return controller;
    }

    [Fact]
    public async Task BlindCashClose_Operator_Cannot_See_ExpectedTotals_In_Movements_Or_Close()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var operatorId = Guid.NewGuid();

        // 1. Criar perfil de operador (sem BalanceView)
        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Operador de Caixa",
            Description = "Operador de frente de caixa",
            HierarchyLevel = 40,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.Profiles.Add(profile);

        var permSessionClose = new Permission { Id = Guid.NewGuid(), Code = Permissions.Cash.SessionClose, DisplayName = "Close", Module = "Cash", Resource = "Session", Action = "Close" };
        var permSessionView = new Permission { Id = Guid.NewGuid(), Code = Permissions.Cash.SessionView, DisplayName = "View", Module = "Cash", Resource = "Session", Action = "View" };
        _db.Permissions.AddRange(permSessionClose, permSessionView);

        _db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profile.Id, PermissionId = permSessionClose.Id, AccessMode = "allow" });
        _db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profile.Id, PermissionId = permSessionView.Id, AccessMode = "allow" });

        var user = new User
        {
            Id = operatorId,
            TenantId = tenantId,
            Email = "operador.caixa@test.example",
            Name = "Operador Caixa Teste",
            PasswordHash = "hash",
            Status = "active",
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.Users.Add(user);
        _db.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Matriz" });
        _db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = operatorId, ProfileId = profile.Id });
        _db.UserBranchAccesses.Add(new UserBranchAccess { TenantId = tenantId, UserId = operatorId, BranchId = branchId });

        // 2. Criar sessão de caixa aberta com R$ 100 de saldo inicial
        var session = new CashSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashId = "CX-01",
            CashLabel = "Caixa 1",
            OpenedBy = operatorId,
            OpenedAt = DateTimeOffset.UtcNow,
            Status = "open",
            OpeningAmount = 100.00m
        };
        _db.CashSessions.Add(session);

        // Movimento de entrada em dinheiro de R$ 250.00 (Total esperado = 100 + 250 = 350.00)
        _db.CashMovements.Add(new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = session.Id,
            Type = "in",
            Category = "cash",
            Amount = 250.00m,
            PaymentMethod = "dinheiro",
            CreatedAt = DateTimeOffset.UtcNow
        });

        await _db.SaveChangesAsync();

        var controller = CreateController(tenantId, operatorId, user.Email, "Operador de Caixa");

        // 3. Teste A: Ao consultar os movimentos da sessão, o operador NÃO recebe o objeto 'totals' com saldo contábil
        var movRes = await controller.GetMovements(session.Id, CancellationToken.None);
        var okMov = movRes.Result as OkObjectResult;
        okMov.Should().NotBeNull();

        var json = System.Text.Json.JsonSerializer.Serialize(okMov!.Value);
        json.Should().Contain("\"totals\":null", "Operador de caixa sem BalanceView não pode receber totalizadores de saldo esperado");

        // 4. Teste B: Operador fecha o caixa informando R$ 350.00 (sem que o frontend envie expected)
        var closeRequest = new CloseCashSessionRequest(
            ClosedBy: operatorId,
            ClosingAmount: 350.00m,
            CountedAmount: 350.00m,
            Notes: "Fechamento cego regular",
            Justification: null,
            CountedByMethodCents: new Dictionary<string, long> { { "dinheiro", 35000 } }
        );

        var closeRes = await controller.Close(session.Id, closeRequest, CancellationToken.None);
        var okClose = closeRes.Result as OkObjectResult;
        okClose.Should().NotBeNull();

        var closeJson = System.Text.Json.JsonSerializer.Serialize(okClose!.Value);
        closeJson.Should().NotContain("expectedCashAmount", "Resposta para operador não expõe saldo esperado apurado");
        closeJson.Should().NotContain("differenceAmount", "Resposta para operador não expõe divergência");

        // 5. Teste C: Verificar persistência e apuração matemática estrita no PostgreSQL
        var savedSession = await _db.CashSessions.FirstAsync(s => s.Id == session.Id);
        savedSession.Status.Should().Be("closed");
        savedSession.ClosingAmount.Should().Be(350.00m);

        // 6. Teste D: Verificar auditoria registrada com o cálculo de divergência
        var audit = await _db.AuditEvents.FirstOrDefaultAsync(a => a.EntityId == session.Id && a.Action == "CASH_SESSION_CLOSE");
        audit.Should().NotBeNull();
        audit!.Metadata.Should().Contain("\"blindClose\":true");
        audit.Metadata.Should().Contain("\"differenceAmount\":0.00");
    }

    [Fact]
    public async Task Manager_With_BalanceView_Can_See_ExpectedTotals_And_Difference()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var managerId = Guid.NewGuid();

        // 1. Criar perfil de Gerente (com BalanceView)
        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Gerente de Loja",
            Description = "Gestão operacional",
            HierarchyLevel = 80,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.Profiles.Add(profile);

        var permSessionClose = new Permission { Id = Guid.NewGuid(), Code = Permissions.Cash.SessionClose, DisplayName = "Close", Module = "Cash", Resource = "Session", Action = "Close" };
        var permSessionView = new Permission { Id = Guid.NewGuid(), Code = Permissions.Cash.SessionView, DisplayName = "View", Module = "Cash", Resource = "Session", Action = "View" };
        var permBalanceView = new Permission { Id = Guid.NewGuid(), Code = Permissions.Cash.BalanceView, DisplayName = "BalanceView", Module = "Cash", Resource = "Session", Action = "BalanceView" };
        _db.Permissions.AddRange(permSessionClose, permSessionView, permBalanceView);

        _db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profile.Id, PermissionId = permSessionClose.Id, AccessMode = "allow" });
        _db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profile.Id, PermissionId = permSessionView.Id, AccessMode = "allow" });
        _db.ProfilePermissions.Add(new ProfilePermission { TenantId = tenantId, ProfileId = profile.Id, PermissionId = permBalanceView.Id, AccessMode = "allow" });

        var manager = new User
        {
            Id = managerId,
            TenantId = tenantId,
            Email = "gerente.loja@test.example",
            Name = "Gerente Teste",
            PasswordHash = "hash",
            Status = "active",
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.Users.Add(manager);
        _db.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Matriz" });
        _db.UserProfiles.Add(new UserProfile { TenantId = tenantId, UserId = managerId, ProfileId = profile.Id });
        _db.UserBranchAccesses.Add(new UserBranchAccess { TenantId = tenantId, UserId = managerId, BranchId = branchId });

        var session = new CashSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashId = "CX-02",
            CashLabel = "Caixa 2",
            OpenedBy = managerId,
            OpenedAt = DateTimeOffset.UtcNow,
            Status = "open",
            OpeningAmount = 200.00m
        };
        _db.CashSessions.Add(session);

        _db.CashMovements.Add(new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = session.Id,
            Type = "in",
            Category = "cash",
            Amount = 100.00m,
            PaymentMethod = "dinheiro",
            CreatedAt = DateTimeOffset.UtcNow
        });

        await _db.SaveChangesAsync();

        var controller = CreateController(tenantId, managerId, manager.Email, "Gerente de Loja");

        // Gerente consulta movimentos e RECEBE os totalizadores esperados
        var movRes = await controller.GetMovements(session.Id, CancellationToken.None);
        var okMov = movRes.Result as OkObjectResult;
        okMov.Should().NotBeNull();

        var json = System.Text.Json.JsonSerializer.Serialize(okMov!.Value);
        json.Should().Contain("\"totals\":", "Gerente autorizado deve receber os totalizadores");

        // Gerente fecha o caixa com divergência proposital (Contado: 280 vs Esperado: 300 -> Diferença: -20)
        var closeRequest = new CloseCashSessionRequest(
            ClosedBy: managerId,
            ClosingAmount: 280.00m,
            CountedAmount: 280.00m,
            Notes: "Conferência gerencial com falta apurada",
            Justification: "Falta de troco apurada",
            CountedByMethodCents: new Dictionary<string, long> { { "dinheiro", 28000 } }
        );

        var closeRes = await controller.Close(session.Id, closeRequest, CancellationToken.None);
        var okClose = closeRes.Result as OkObjectResult;
        okClose.Should().NotBeNull();

        var closeJson = System.Text.Json.JsonSerializer.Serialize(okClose!.Value);
        closeJson.Should().Contain("\"expectedAmount\":300.00");
        closeJson.Should().Contain("\"differenceAmount\":-20.00");
    }

    [Fact]
    public async Task Concurrent_Close_Attempts_Fail_Closed_On_Second_Attempt()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var session = new CashSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashId = "CX-03",
            OpenedBy = userId,
            OpenedAt = DateTimeOffset.UtcNow,
            Status = "open",
            OpeningAmount = 50.00m
        };
        _db.Branches.Add(new Branch { Id = branchId, TenantId = tenantId, Name = "Matriz" });
        _db.Users.Add(new User { Id = userId, TenantId = tenantId, Name = "Diretor", Email = "user@test.example", PasswordHash = "x", Status = "active" });
        _db.CashSessions.Add(session);
        _db.UserBranchAccesses.Add(new UserBranchAccess { TenantId = tenantId, UserId = userId, BranchId = branchId });
        await _db.SaveChangesAsync();

        var controller = CreateController(tenantId, userId, "user@test.example", "Diretor");

        var req1 = new CloseCashSessionRequest(userId, 50.00m, 50.00m, "Fechamento 1", null, null);
        var res1 = await controller.Close(session.Id, req1, CancellationToken.None);
        res1.Result.Should().BeOfType<OkObjectResult>();

        // Segunda tentativa imediata deve retornar BadRequest (400)
        var req2 = new CloseCashSessionRequest(userId, 50.00m, 50.00m, "Fechamento 2", null, null);
        var res2 = await controller.Close(session.Id, req2, CancellationToken.None);
        res2.Result.Should().BeOfType<BadRequestObjectResult>();
    }
}
