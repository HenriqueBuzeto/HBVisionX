using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.FinancialApproval;
using OticaSaas.Application.Services.FinancialApproval.Dtos;
using OticaSaas.Application.Services.FinancialApproval.Executors;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FinancialApprovalEngineIntegrationTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public FinancialApprovalEngineIntegrationTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Engine_DeterministicPolicySelection_CreatesMultiStepRequest()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var executors = new List<IFinancialApprovalOperationExecutor> { new RefundReceivableApprovalExecutor() };
        var engine = new FinancialApprovalEngineService(context, executors, NullLogger<FinancialApprovalEngineService>.Instance);

        // Seed 2 policies: low priority vs high priority
        var policyLow = new FinancialApprovalPolicy
        {
            TenantId = tenantId,
            BranchId = branchId,
            OperationType = ApprovalOperationType.REFUND_RECEIVABLE,
            PolicyName = "Política Baixa",
            MinAmount = 100m,
            MaxAmount = 10000m,
            RequiredPermissionCode = "perm.low",
            RequiredApprovalsCount = 1,
            PriorityOrder = 1,
            AllowSelfApproval = false
        };
        var policyHigh = new FinancialApprovalPolicy
        {
            TenantId = tenantId,
            BranchId = branchId,
            OperationType = ApprovalOperationType.REFUND_RECEIVABLE,
            PolicyName = "Política Alta Prioridade",
            MinAmount = 500m,
            MaxAmount = 5000m,
            RequiredPermissionCode = "perm.high",
            RequiredApprovalsCount = 2,
            PriorityOrder = 10,
            AllowSelfApproval = false
        };

        context.FinancialApprovalPolicies.AddRange(policyLow, policyHigh);
        await context.SaveChangesAsync();

        var input = new CreateApprovalRequestInputDto(
            TenantId: tenantId,
            BranchId: branchId,
            OperationType: ApprovalOperationType.REFUND_RECEIVABLE,
            SourceEntityType: "FinancialReceivable",
            SourceEntityId: Guid.NewGuid().ToString(),
            SourceNumber: "REC-2026-100",
            RequestedAmount: 1200m,
            RequestedByUserId: "user_solicitante",
            Reason: "Estorno aprovado comercialmente",
            PayloadSnapshotJson: "{\"Amount\": 1200}"
        );

        var request = await engine.EvaluateAndCreateRequestAsync(input);

        Assert.NotNull(request);
        Assert.Equal(policyHigh.Id, request.PolicyId); // Must select high priority policy
        Assert.Equal(2, request.Steps.Count);
        Assert.Equal(FinancialApprovalRequestStatus.PENDING, request.Status);
    }

    [Fact]
    public async Task Engine_MakerCheckerEnforcement_BlocksSelfApproval()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

        var executors = new List<IFinancialApprovalOperationExecutor> { new RefundReceivableApprovalExecutor() };
        var engine = new FinancialApprovalEngineService(context, executors, NullLogger<FinancialApprovalEngineService>.Instance);

        var policy = new FinancialApprovalPolicy
        {
            TenantId = tenantId,
            BranchId = branchId,
            OperationType = ApprovalOperationType.REFUND_RECEIVABLE,
            PolicyName = "Política Maker Checker",
            MinAmount = 0m,
            MaxAmount = 10000m,
            RequiredPermissionCode = "perm.mgr",
            RequiredApprovalsCount = 1,
            PriorityOrder = 5,
            AllowSelfApproval = false // Maker Checker active
        };
        context.FinancialApprovalPolicies.Add(policy);
        await context.SaveChangesAsync();

        var request = await engine.EvaluateAndCreateRequestAsync(new CreateApprovalRequestInputDto(
            TenantId: tenantId, BranchId: branchId, OperationType: ApprovalOperationType.REFUND_RECEIVABLE,
            SourceEntityType: "Receivable", SourceEntityId: "123", SourceNumber: "REC-01", RequestedAmount: 300m,
            RequestedByUserId: "user_same_person", Reason: "Teste Auto-aprovação", PayloadSnapshotJson: "{}"
        ));

        var stepId = request.Steps[0].Id;

        // Requester trying to approve own request must throw SelfApprovalBlockedException
        var decisionInput = new MakeDecisionInputDto(
            RequestId: request.Id,
            StepId: stepId,
            ApproverUserId: "user_same_person", // SAME USER AS REQUESTER
            UserPermissionCode: "perm.mgr",
            Approve: true,
            Comment: "Aprovando minha própria solicitação"
        );

        await Assert.ThrowsAsync<SelfApprovalBlockedException>(() => engine.ProcessStepDecisionAsync(decisionInput));
    }

    [Fact]
    public async Task Engine_MultiStepSequenceAndTerminalRejection_WorksCorrectly()
    {
        var executors = new List<IFinancialApprovalOperationExecutor> { new RefundReceivableApprovalExecutor() };
        Guid requestId;
        Guid step1Id;
        Guid step2Id;

        using (var context = _fixture.CreateContext())
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);

            var engine = new FinancialApprovalEngineService(context, executors, NullLogger<FinancialApprovalEngineService>.Instance);

            var policy = new FinancialApprovalPolicy
            {
                TenantId = tenantId,
                BranchId = branchId,
                OperationType = ApprovalOperationType.REFUND_RECEIVABLE,
                PolicyName = "Política 2 Passos",
                MinAmount = 0m,
                MaxAmount = 10000m,
                RequiredPermissionCode = "perm.mgr",
                RequiredApprovalsCount = 2,
                PriorityOrder = 5,
                AllowSelfApproval = false
            };
            context.FinancialApprovalPolicies.Add(policy);
            await context.SaveChangesAsync();

            var request = await engine.EvaluateAndCreateRequestAsync(new CreateApprovalRequestInputDto(
                TenantId: tenantId, BranchId: branchId, OperationType: ApprovalOperationType.REFUND_RECEIVABLE,
                SourceEntityType: "Receivable", SourceEntityId: "123", SourceNumber: "REC-02", RequestedAmount: 300m,
                RequestedByUserId: "user_solicitante", Reason: "Teste Sequência", PayloadSnapshotJson: "{}"
            ));

            requestId = request.Id;
            step1Id = request.Steps[0].Id;
            step2Id = request.Steps[1].Id;

            // 1. Trying to approve Step 2 before Step 1 must throw ApprovalStepSequenceException
            await Assert.ThrowsAsync<ApprovalStepSequenceException>(() => engine.ProcessStepDecisionAsync(new MakeDecisionInputDto(
                RequestId: requestId, StepId: step2Id, ApproverUserId: "user_manager_2", UserPermissionCode: "perm.mgr", Approve: true, Comment: "Fora de ordem"
            )));
        }

        // 2. Rejecting Step 1 leads to Terminal REJECTED status
        using (var context2 = _fixture.CreateContext())
        {
            var engine2 = new FinancialApprovalEngineService(context2, executors, NullLogger<FinancialApprovalEngineService>.Instance);

            var rejectedRes = await engine2.ProcessStepDecisionAsync(new MakeDecisionInputDto(
                RequestId: requestId, StepId: step1Id, ApproverUserId: "user_manager_1", UserPermissionCode: "perm.mgr", Approve: false, Comment: "Rejeitado no passo 1"
            ));

            Assert.Equal(FinancialApprovalRequestStatus.REJECTED, rejectedRes.Status);
            Assert.Equal(ApprovalStepStatus.REJECTED, rejectedRes.Steps[0].Status);
        }
    }
}
