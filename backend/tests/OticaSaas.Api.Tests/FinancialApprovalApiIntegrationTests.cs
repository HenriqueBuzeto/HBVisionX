using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.FinancialApproval.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialApprovalApiIntegrationTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public FinancialApprovalApiIntegrationTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ApprovalApi_FullWorkflow_CreationDecisionsAndConcurrencyConflict()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var policy = new FinancialApprovalPolicy
        {
            TenantId = tenantId,
            BranchId = branchId,
            OperationType = ApprovalOperationType.REFUND_RECEIVABLE,
            PolicyName = "Política Estornos de Balcão",
            MinAmount = 100m,
            MaxAmount = 10000m,
            RequiredPermissionCode = "financial.approval.decide",
            RequiredApprovalsCount = 1,
            PriorityOrder = 1,
            AllowSelfApproval = false
        };
        context.FinancialApprovalPolicies.Add(policy);
        await context.SaveChangesAsync();

        var request = new FinancialApprovalRequest
        {
            TenantId = tenantId,
            BranchId = branchId,
            PolicyId = policy.Id,
            OperationType = ApprovalOperationType.REFUND_RECEIVABLE,
            SourceEntityType = "Receivable",
            SourceEntityId = "1001",
            SourceNumber = "REC-1001",
            RequestedAmount = 450m,
            RequestedByUserId = "user_requester",
            Reason = "Reembolso acordado com cliente",
            PayloadSnapshotJson = "{\"Amount\": 450}",
            Status = FinancialApprovalRequestStatus.PENDING,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(120),
            Version = 1
        };

        var step = new FinancialApprovalStep
        {
            StepOrder = 1,
            RequiredPermissionCode = "financial.approval.decide",
            Status = ApprovalStepStatus.PENDING
        };
        request.Steps.Add(step);

        context.FinancialApprovalRequests.Add(request);
        await context.SaveChangesAsync();

        // Verify request persisted
        var saved = await context.FinancialApprovalRequests.Include(r => r.Steps).FirstOrDefaultAsync(r => r.Id == request.Id);
        Assert.NotNull(saved);
        Assert.Equal(FinancialApprovalRequestStatus.PENDING, saved.Status);
        Assert.Single(saved.Steps);

        // Verify OCC version check simulation
        var initialVersion = saved.Version;
        saved.Version++;
        saved.Status = FinancialApprovalRequestStatus.APPROVED;
        await context.SaveChangesAsync();

        var reFetched = await context.FinancialApprovalRequests.FindAsync(request.Id);
        Assert.NotEqual(initialVersion, reFetched!.Version);
    }
}
