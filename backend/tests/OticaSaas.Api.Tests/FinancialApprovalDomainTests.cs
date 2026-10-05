using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialApprovalDomainTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public FinancialApprovalDomainTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ApprovalDomain_PersistsPolicyRequestsStepsAndAuditLogs_WithConcurrencyToken()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        // 1. Create FinancialApprovalPolicy (Multi-step + Maker-Checker Protection)
        var policy = new FinancialApprovalPolicy
        {
            TenantId = tenantId,
            BranchId = branchId,
            OperationType = ApprovalOperationType.REFUND_RECEIVABLE,
            PolicyName = "Alçada de Estornos Acima de R$ 500",
            MinAmount = 500m,
            MaxAmount = 5000m,
            RequiredPermissionCode = "financial.approval.manager",
            RequiredApprovalsCount = 2, // Multi-level
            SlaMinutes = 120,
            IsActive = true,
            PriorityOrder = 10,
            AllowSelfApproval = false // Maker-Checker
        };
        context.FinancialApprovalPolicies.Add(policy);
        await context.SaveChangesAsync();

        // 2. Create FinancialApprovalRequest with PayloadSnapshotJson
        var request = new FinancialApprovalRequest
        {
            TenantId = tenantId,
            BranchId = branchId,
            PolicyId = policy.Id,
            OperationType = ApprovalOperationType.REFUND_RECEIVABLE,
            SourceEntityType = "FinancialReceivable",
            SourceEntityId = Guid.NewGuid().ToString(),
            SourceNumber = "REC-2026-999",
            RequestedAmount = 1500m,
            RequestedByUserId = "user_requester",
            Reason = "Estorno solicitado por insatisfação com produto",
            PayloadSnapshotJson = "{\"OriginalAmount\": 1500, \"Customer\": \"Cliente Teste\"}",
            Status = FinancialApprovalRequestStatus.PENDING,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(120),
            Version = 1
        };

        // Add 2 approval steps
        request.Steps.Add(new FinancialApprovalStep
        {
            StepOrder = 1,
            RequiredPermissionCode = "financial.approval.manager",
            Status = ApprovalStepStatus.PENDING
        });
        request.Steps.Add(new FinancialApprovalStep
        {
            StepOrder = 2,
            RequiredPermissionCode = "financial.approval.director",
            Status = ApprovalStepStatus.PENDING
        });

        // Add initial audit log
        request.AuditLogs.Add(new FinancialApprovalAuditLog
        {
            Action = "REQUESTED",
            StepOrder = 0,
            PerformedByUserId = "user_requester",
            Timestamp = DateTimeOffset.UtcNow,
            PolicyVersionApplied = "v1",
            Comment = "Solicitação aberta no sistema"
        });

        context.FinancialApprovalRequests.Add(request);
        await context.SaveChangesAsync();

        // 3. Verify Database Persistence & Relationships
        var savedRequest = await context.FinancialApprovalRequests
            .Include(r => r.Policy)
            .Include(r => r.Steps)
            .Include(r => r.AuditLogs)
            .FirstOrDefaultAsync(r => r.Id == request.Id);

        Assert.NotNull(savedRequest);
        Assert.Equal(ApprovalOperationType.REFUND_RECEIVABLE, savedRequest.OperationType);
        Assert.Equal(1500m, savedRequest.RequestedAmount);
        Assert.Equal(2, savedRequest.Steps.Count);
        Assert.True(savedRequest.Version > 0);

        // 4. Test Concurrency OCC Token Update
        var initialVersion = savedRequest.Version;
        savedRequest.Version++;
        savedRequest.Status = FinancialApprovalRequestStatus.IN_REVIEW;
        await context.SaveChangesAsync();

        var updatedRequest = await context.FinancialApprovalRequests.FindAsync(request.Id);
        Assert.Equal(FinancialApprovalRequestStatus.IN_REVIEW, updatedRequest!.Status);
        Assert.NotEqual(initialVersion, updatedRequest.Version);
    }
}
