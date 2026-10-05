using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Conventions.Handlers;

public class ApplyConventionToSaleCommandHandler : IRequestHandler<Commands.ApplyConventionToSaleCommand, Guid>
{
    private readonly AppDbContext _context;

    public ApplyConventionToSaleCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(Commands.ApplyConventionToSaleCommand request, CancellationToken cancellationToken)
    {
        // Valida convênio ativo e vigência
        var convention = await _context.Conventions
            .Include(c => c.Rules)
            .FirstOrDefaultAsync(c => c.Id == request.ConventionId && c.TenantId == request.TenantId, cancellationToken);
            
        if (convention == null)
            throw new NotFoundException(nameof(Convention), request.ConventionId);
            
        if (!convention.IsActive)
            throw new ValidationException("O Convênio selecionado está inativo.");
            
        if (convention.ValidUntil.HasValue && convention.ValidUntil.Value < DateTimeOffset.UtcNow)
            throw new ValidationException("O Convênio selecionado já está expirado.");

        // Valida membro
        var member = await _context.ConventionMembers
            .FirstOrDefaultAsync(m => m.ConventionId == convention.Id && m.CustomerId == request.CustomerId && m.IsActive, cancellationToken);
            
        if (member == null)
            throw new ValidationException("O cliente não possui vínculo ativo com este Convênio.");

        if (member.ValidUntil.HasValue && member.ValidUntil.Value < DateTimeOffset.UtcNow)
            throw new ValidationException("O vínculo do cliente com o Convênio já expirou.");

        // Valida venda
        var sale = await _context.Set<Sale>()
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == request.SaleId && s.TenantId == request.TenantId, cancellationToken);
            
        if (sale == null)
            throw new NotFoundException(nameof(Sale), request.SaleId);

        // Aplica regra (assume a primeira regra ativa para simplicidade; em prod, o motor escolhe)
        var rule = convention.Rules.FirstOrDefault(r => r.IsActive);
        if (rule == null)
            throw new ValidationException("Nenhuma regra ativa encontrada para o Convênio selecionado.");

        // Idempotency Check
        var existingUsage = await _context.ConventionUsages
            .FirstOrDefaultAsync(u => u.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            
        if (existingUsage != null)
            return existingUsage.Id; // Already applied

        decimal totalDiscount = 0;
        
        foreach (var item in sale.Items)
        {
            // O desconto comercial atua sobre o item, registrando o snapshot
            if (rule.DiscountPercentage.HasValue && rule.DiscountPercentage.Value > 0)
            {
                var discountAmt = item.UnitPrice * (rule.DiscountPercentage.Value / 100m);
                item.DiscountAmount += discountAmt; // Apply at the extension point
                totalDiscount += discountAmt * item.Quantity;
            }
            else if (rule.DiscountFixedAmount.HasValue)
            {
                item.DiscountAmount += rule.DiscountFixedAmount.Value;
                totalDiscount += rule.DiscountFixedAmount.Value * item.Quantity;
            }
        }
        
        // Verifica limite se houver
        if (rule.MaxDiscountLimitAmount.HasValue && totalDiscount > rule.MaxDiscountLimitAmount.Value)
        {
            // Rateio proporcional ou block
            throw new ValidationException($"O limite de desconto deste convênio (R$ {rule.MaxDiscountLimitAmount.Value}) foi excedido pela venda.");
        }

        var usage = new ConventionUsage
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            ConventionId = convention.Id,
            ConventionRuleId = rule.Id,
            ConventionMemberId = member.Id,
            SaleId = sale.Id,
            DiscountApplied = totalDiscount,
            EligibleAmount = sale.Items.Sum(i => i.UnitPrice * i.Quantity),
            SnapshotRulePercentage = rule.DiscountPercentage ?? 0,
            SnapshotRuleFixedAmount = rule.DiscountFixedAmount ?? 0,
            IdempotencyKey = request.IdempotencyKey
        };
        
        var log = new ConventionEventLog
        {
            Id = Guid.NewGuid(),
            ConventionId = convention.Id,
            TenantId = request.TenantId,
            EventType = "USAGE_APPLIED",
            Reason = $"Convênio aplicado na Venda {sale.SaleNumber} com desconto de {totalDiscount}",
            RelatedSaleId = sale.Id,
            RelatedMemberId = member.Id
        };

        _context.ConventionUsages.Add(usage);
        _context.ConventionEventLogs.Add(log);
        
        // Incrementa OCC da venda para persistir as alterações de desconto
        sale.Version++;

        await _context.SaveChangesAsync(cancellationToken);

        return usage.Id;
    }
}
