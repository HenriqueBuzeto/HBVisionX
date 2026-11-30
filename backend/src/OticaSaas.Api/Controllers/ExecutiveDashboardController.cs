using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("dashboard/executive")]
public sealed class ExecutiveDashboardController(AppDbContext db, IBranchAccessService branchAccess, IPermissionEngine permissions) : ControllerBase
{
    public sealed record Metric(string Key,string Label,decimal? Value,string Format,string Basis);

    [HttpGet("{section}")]
    [RequirePermission(Permissions.Dashboard.View)]
    public async Task<IActionResult> Get(string section,[FromQuery] DateOnly? startDate,[FromQuery] DateOnly? endDate,
        [FromQuery] Guid? branchId,CancellationToken ct)
    {
        var tenant = TenantUserResolver.GetTenantId(User,Request.Headers);
        var actor = TenantUserResolver.GetUserId(User);
        var branches = (await branchAccess.GetAllowedBranchIdsAsync(tenant,actor,ct)).ToArray();
        if (branchId.HasValue && !branches.Contains(branchId.Value)) return Forbid();
        if (branchId.HasValue) branches = new[]{branchId.Value};
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var end = endDate ?? today;
        var start = startDate ?? new DateOnly(end.Year,end.Month,1);
        if (end < start || end.DayNumber-start.DayNumber > 366 || end == DateOnly.MaxValue)
            return BadRequest(new { message="Período inválido (máximo de 367 dias)." });
        var from = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue),TimeSpan.Zero);
        var until = new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue),TimeSpan.Zero);
        var metrics = new List<Metric>();
        void Add(string key,string label,decimal? value,string format,string basis) => metrics.Add(new(key,label,value,format,basis));
        async Task<bool> Can(string code) { var result=await permissions.EvaluateAsync(tenant,actor,code,EnforcementMode.Enforced,ct);return result.Allowed&&!result.ShadowModeWouldDeny; }
        var sales = db.Sales.AsNoTracking().Where(s=>s.TenantId==tenant && branches.Contains(s.BranchId) && s.DeletedAt==null && s.Status=="completed" && s.SoldAt>=from && s.SoldAt<until);
        var orders = db.OpticalServiceOrders.AsNoTracking().Where(s=>s.TenantId==tenant && branches.Contains(s.BranchId) && s.DeletedAt==null);
        var stock = db.StockBalances.AsNoTracking().Where(s=>s.TenantId==tenant && branches.Contains(s.BranchId) && s.DeletedAt==null && s.Status=="active");
        var receivables=db.FinancialReceivables.AsNoTracking().Where(r=>r.TenantId==tenant && branches.Contains(r.BranchId) && r.DeletedAt==null && (r.Status=="OPEN" || r.Status=="open" || r.Status=="PARTIALLY_PAID" || r.Status=="partially_paid"));
        var payables=db.FinancialPayables.AsNoTracking().Where(r=>r.TenantId==tenant && branches.Contains(r.BranchId) && r.DeletedAt==null && (r.Status=="OPEN" || r.Status=="open" || r.Status=="PARTIALLY_PAID" || r.Status=="partially_paid"));
        var openOrders=orders.Where(o=>o.Status!=ServiceOrderStatus.DELIVERED && o.Status!=ServiceOrderStatus.CANCELED);
        switch(section)
        {
            case "visao-geral":
            case "comercial":
            case "filiais":
                if(!await Can(Permissions.Sales.View)) return Forbid();
                var count=await sales.CountAsync(ct);
                if(await Can(Permissions.Dashboard.KpiSalesCountView)) Add("sales","Vendas concluídas",count,"number","Vendas concluídas no período.");
                if(await Can(Permissions.Dashboard.KpiRevenueView)) Add("revenue","Total vendido",await sales.SumAsync(s=>s.TotalAmount,ct),"currency","Total das vendas concluídas no período, após descontos.");
                if(await Can(Permissions.Dashboard.KpiAverageTicketView)) Add("ticket","Ticket médio",count==0?null:await sales.SumAsync(s=>s.TotalAmount,ct)/count,"currency","Total vendido dividido pelas vendas concluídas.");
                if(section=="filiais")
                {
                    var names=await db.Branches.AsNoTracking().Where(b=>b.TenantId==tenant && branches.Contains(b.Id) && b.DeletedAt==null).Select(b=>new{b.Id,b.Name}).ToListAsync(ct);
                    var grouped=await sales.GroupBy(s=>s.BranchId).Select(g=>new{BranchId=g.Key,Count=g.Count(),Total=g.Sum(s=>s.TotalAmount)}).ToListAsync(ct);
                    foreach(var b in names)
                    {
                        var row=grouped.SingleOrDefault(g=>g.BranchId==b.Id);
                        if(await Can(Permissions.Dashboard.KpiRevenueView)) Add("branch-"+b.Id,b.Name,row?.Total??0,"currency","Total vendido nesta filial.");
                    }
                }
                break;
            case "estoque":
                if(!await Can(Permissions.Stock.View)) return Forbid();
                Add("physical","Quantidade física",await stock.SumAsync(s=>s.PhysicalQuantity,ct),"number","Saldo físico atual de depósitos e variantes.");
                Add("available","Quantidade disponível",await stock.SumAsync(s=>s.PhysicalQuantity-s.ReservedQuantity-s.BlockedQuantity-s.QuarantineQuantity,ct),"number","Físico menos reservas, bloqueios e quarentena.");
                Add("reserved","Quantidade reservada",await stock.SumAsync(s=>s.ReservedQuantity,ct),"number","Saldo reservado atual.");
                if(await Can(Permissions.Stock.CostView)&&await Can(Permissions.Dashboard.KpiStockValueView))
                {
                    var missing=await stock.AnyAsync(s=>s.PhysicalQuantity>0&&!s.AverageCost.HasValue,ct);
                    Add("value","Valor do estoque",missing?null:await stock.SumAsync(s=>s.PhysicalQuantity*(s.AverageCost??0),ct),"currency","Custo médio ponderado; indisponível se há saldo sem custo.");
                }
                break;
            case "financeiro":
            case "forecast":
                if(!await Can(Permissions.Finance.DashboardView)||!await Can(Permissions.Finance.ReceivablesView)||!await Can(Permissions.Finance.PayablesView)) return Forbid();
                // Canonical entity balance includes payments, discounts and reversals.
                var rec=await receivables.Include(r=>r.Payments).Include(r=>r.Reversals)
                    .Where(r=>section=="financeiro" || (r.DueDate>=today && r.DueDate<=today.AddDays(30))).AsSplitQuery().ToListAsync(ct);
                var pay=await payables.Include(r=>r.Payments).Include(r=>r.Reversals)
                    .Where(r=>section=="financeiro" || (r.DueDate>=today && r.DueDate<=today.AddDays(30))).AsSplitQuery().ToListAsync(ct);
                Add("receivable",section=="forecast"?"Recebimentos previstos em 30 dias":"Recebíveis em aberto",rec.Sum(r=>r.RemainingAmount),"currency","Saldo de títulos existentes; não é previsão estatística.");
                Add("payable",section=="forecast"?"Pagamentos previstos em 30 dias":"Pagáveis em aberto",pay.Sum(r=>r.RemainingAmount),"currency","Saldo de títulos existentes.");
                if(section=="forecast") Add("net","Fluxo previsto líquido",rec.Sum(r=>r.RemainingAmount)-pay.Sum(r=>r.RemainingAmount),"currency","Entradas menos saídas programadas; não representa saldo bancário.");
                else { Add("overdue-rec","Recebíveis vencidos",rec.Where(r=>r.DueDate<today).Sum(r=>r.RemainingAmount),"currency","Títulos vencidos ainda em aberto."); Add("overdue-pay","Pagáveis vencidos",pay.Where(r=>r.DueDate<today).Sum(r=>r.RemainingAmount),"currency","Títulos vencidos ainda em aberto."); }
                break;
            case "laboratorio":
            case "operacoes":
                if(!await Can(Permissions.OS.View)) return Forbid();
                Add("open-os","Ordens em aberto",await openOrders.CountAsync(ct),"number","Ordens não entregues nem canceladas.");
                Add("overdue-os","Ordens atrasadas",await openOrders.CountAsync(o=>o.ExpectedDeliveryAt<DateTimeOffset.UtcNow,ct),"number","Ordens abertas com data prometida vencida.");
                var delivered=orders.Where(o=>o.Status==ServiceOrderStatus.DELIVERED&&o.DeliveredAt>=from&&o.DeliveredAt<until);
                Add("delivered","Ordens entregues",await delivered.CountAsync(ct),"number","Entregas no período selecionado.");
                var scheduled=delivered.Where(o=>o.ExpectedDeliveryAt.HasValue);
                var scheduledCount=await scheduled.CountAsync(ct);
                Add("sla","Entregas no prazo",scheduledCount==0?null:100m*await scheduled.CountAsync(o=>o.DeliveredAt<=o.ExpectedDeliveryAt,ct)/scheduledCount,"percent","Apenas entregas com data prometida registrada.");
                break;
            case "clientes":
                if(!await Can(Permissions.Customers.View)||!await Can(Permissions.Sales.View)) return Forbid();
                var clients=sales.Where(s=>s.CustomerId.HasValue);
                Add("buyers","Clientes compradores",await clients.Select(s=>s.CustomerId).Distinct().CountAsync(ct),"number","Clientes distintos com venda concluída no período.");
                Add("repeat","Clientes com recompra",await clients.GroupBy(s=>s.CustomerId).Where(g=>g.Count()>1).CountAsync(ct),"number","Clientes com duas ou mais vendas concluídas no período.");
                break;
            case "metas":
                if(!await Can(Permissions.Sales.GoalsView)) return Forbid();
                var month=$"{end.Year:D4}-{end.Month:D2}";
                var goals=db.SalesGoals.AsNoTracking().Where(g=>g.TenantId==tenant && g.BranchId.HasValue && branches.Contains(g.BranchId.Value) && !g.SellerId.HasValue && g.DeletedAt==null && g.CompetencyPeriod==month && g.Status!="CANCELED");
                var goalCount=await goals.CountAsync(ct);
                var target=await goals.SumAsync(g=>g.TargetAmount,ct);
                var realized=await goals.SumAsync(g=>g.RealizedAmount,ct);
                Add("target","Meta de filiais",goalCount==0?null:target,"currency","Metas de filial da competência "+month+"; sem sobrepor metas individuais.");
                Add("realized","Realizado registrado",goalCount==0?null:realized,"currency","Progresso armazenado nas metas de filial.");
                Add("goal-progress","Atingimento",target<=0?null:100m*realized/target,"percent","Realizado dividido pela meta registrada.");
                break;
            case "alertas":
                if(await Can(Permissions.OS.View)) Add("os-alert","Ordens atrasadas",await openOrders.CountAsync(o=>o.ExpectedDeliveryAt<DateTimeOffset.UtcNow,ct),"number","Ordens em aberto com prazo vencido.");
                if(await Can(Permissions.Stock.AlertsView)) Add("stock-alert","Saldos sem disponibilidade",await stock.CountAsync(s=>s.PhysicalQuantity-s.ReservedQuantity-s.BlockedQuantity-s.QuarantineQuantity<=0,ct),"number","Saldos ativos com disponibilidade não positiva.");
                if(await Can(Permissions.Finance.ReceivablesView)) Add("rec-alert","Títulos a receber vencidos",await receivables.CountAsync(r=>r.DueDate<today,ct),"number","Títulos abertos com vencimento anterior à data atual.");
                break;
            default: return NotFound();
        }
        return Ok(new { section,startDate=start,endDate=end,timeZone="UTC",generatedAt=DateTimeOffset.UtcNow,branchCount=branches.Length,metrics });
    }
}
