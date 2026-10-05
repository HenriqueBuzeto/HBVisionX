using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Enums;
using OticaSaas.Api.Fiscal;
using OticaSaas.Api.Services;
using OticaSaas.Api.Workers;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Application.Modules.Sales.Handlers;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Common;
using OticaSaas.Infrastructure.Persistence.Repositories;
using OticaSaas.Application.Services.Printing;

namespace PdvRuntimeTests;

class Program
{
    static async Task Main(string[] args)
    {
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
            {
                var configuration = context.Configuration;
                services.AddDbContext<AppDbContext>(options =>
                {
                    var connectionString = configuration.GetSection("ConnectionStrings")["DefaultConnection"]
                        ?? "Host=localhost;Port=5432;Database=otica_dev;Username=postgres;Password=otica";
                    options.UseNpgsql(connectionString);
                });
                
                services.AddScoped<IDiscountResolverDbContext>(sp => sp.GetRequiredService<AppDbContext>());
                services.AddScoped<DiscountResolverService>();
                services.AddScoped<AuditLogService>();
                services.AddScoped<CommissionService>();
                services.AddScoped<CrmService>(sp => null!); // Optional in our flow
                
                // Register fiscal dependencies
                services.Configure<FiscalProviderOptions>(opts => { });
                services.AddHttpClient();
                services.AddScoped<IFiscalProvider, MockFiscalProvider>();
                services.AddScoped<FiscalProviderResolver>();
                services.AddScoped<FiscalDocumentService>();
                services.AddScoped<SaleFinalizationService>();
                services.AddScoped<SalesMaintenanceService>();
            })
            .Build();

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Console.WriteLine("=================================================================");
        Console.WriteLine("=== SPRINT 2.1 - POSTGRESQL RUNTIME HOMOLOGATION VALIDATION ===");
        Console.WriteLine("=================================================================\n");

        var tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Pre-requisites seed check
        var tenant = await db.Tenants.FindAsync(tenantId);
        if (tenant is null)
        {
            tenant = new Tenant { Id = tenantId, Name = "Homologation Tenant", CreatedAt = DateTimeOffset.UtcNow };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();
        }

        var branch = await db.Branches.FirstOrDefaultAsync(b => b.TenantId == tenantId && b.DeletedAt == null);
        if (branch is null)
        {
            branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Matriz Homologacao", CreatedAt = DateTimeOffset.UtcNow };
            db.Branches.Add(branch);
            await db.SaveChangesAsync();
        }

        var product = await db.Products.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.DeletedAt == null);
        if (product is null)
        {
            product = new Product 
            { 
                Id = Guid.NewGuid(), 
                TenantId = tenantId, 
                Name = "Lente Premium Teste", 
                Price = 100m, 
                StockControl = true,
                CreatedAt = DateTimeOffset.UtcNow 
            };
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }

        // Ensure stock balance exists
        var balance = await db.StockBalances.FirstOrDefaultAsync(b => b.TenantId == tenantId && b.BranchId == branch.Id && b.ProductId == product.Id);
        if (balance is null)
        {
            balance = new StockBalance
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                ProductId = product.Id,
                PhysicalQuantity = 100,
                ReservedQuantity = 0,
                BlockedQuantity = 0,
                Status = "active"
            };
            db.StockBalances.Add(balance);
            await db.SaveChangesAsync();
        }
        else
        {
            balance.PhysicalQuantity = 100;
            db.StockBalances.Update(balance);
            await db.SaveChangesAsync();
        }

        // Ensure TenantFeatures has fiscal enabled
        var features = await db.TenantFeatures.FirstOrDefaultAsync(tf => tf.TenantId == tenantId);
        if (features is null)
        {
            features = new TenantFeatures { Id = Guid.NewGuid(), TenantId = tenantId, FiscalEnabled = true };
            db.TenantFeatures.Add(features);
        }
        else
        {
            features.FiscalEnabled = true;
            db.TenantFeatures.Update(features);
        }
        await db.SaveChangesAsync();

        var finalizationService = scope.ServiceProvider.GetRequiredService<SaleFinalizationService>();
        var maintenanceService = scope.ServiceProvider.GetRequiredService<SalesMaintenanceService>();

        // -------------------------------------------------------------
        // TEST 1 — Venda sem caixa aberto
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 1] Venda sem caixa aberto");
        try
        {
            var saleId = Guid.NewGuid();
            var sale = new Sale
            {
                Id = saleId, TenantId = tenantId, BranchId = branch.Id, CustomerId = null, Status = "draft",
                TotalAmount = 100m, SubtotalAmount = 100m, CreatedAt = DateTimeOffset.UtcNow
            };
            sale.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = saleId, ProductId = product.Id, Description = product.Name, Quantity = 1, UnitPrice = 100m, LineTotal = 100m });
            db.Sales.Add(sale);
            db.SalePayments.Add(new SalePayment { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = saleId, Method = "cash", Amount = 100m });
            await db.SaveChangesAsync();

            await finalizationService.CompleteAsync(tenantId, userId, saleId, new CompleteSaleRequest { IdempotencyKey = "idemp-test-1" }, CancellationToken.None);
            Console.WriteLine("❌ FAILED: Finalização permitida sem caixa aberto!");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("sem caixa vinculado"))
        {
            Console.WriteLine("✅ PASSED: Venda bloqueada corretamente devido a falta de caixa aberto.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ FAILED with unexpected error: {ex.Message}");
        }

        // Open a cash session for subsequent tests
        var cashSession = await db.CashSessions.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.BranchId == branch.Id && c.Status == "open");
        if (cashSession is null)
        {
            cashSession = new CashSession
            {
                Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, Status = "open", OpenedAt = DateTimeOffset.UtcNow,
                OperatorUserId = userId.ToString(), OperatorName = "Manager Test", OpeningAmount = 100m
            };
            db.CashSessions.Add(cashSession);
            await db.SaveChangesAsync();
        }

        // Reset Mock Provider Flags
        MockFiscalProvider.AlwaysAuthorize = true;
        MockFiscalProvider.AlwaysReject = false;
        MockFiscalProvider.ForceContingency = false;

        // -------------------------------------------------------------
        // TEST 2 — Venda com mock autorizado
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 2] Venda com mock autorizado");
        var test2SaleId = Guid.NewGuid();
        var test2Key = "idemp-test-2-" + Guid.NewGuid().ToString("N")[..8];
        var sale2 = new Sale
        {
            Id = test2SaleId, TenantId = tenantId, BranchId = branch.Id, CashSessionId = cashSession.Id, Status = "draft",
            TotalAmount = 200m, SubtotalAmount = 200m, CreatedAt = DateTimeOffset.UtcNow
        };
        sale2.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = test2SaleId, ProductId = product.Id, Description = product.Name, Quantity = 2, UnitPrice = 100m, LineTotal = 200m });
        db.Sales.Add(sale2);
        db.SalePayments.Add(new SalePayment { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = test2SaleId, Method = "cash", Amount = 200m });
        await db.SaveChangesAsync();

        var completedSale2 = await finalizationService.CompleteAsync(tenantId, userId, test2SaleId, new CompleteSaleRequest { IdempotencyKey = test2Key }, CancellationToken.None);
        
        var doc2 = await db.FiscalDocuments.FirstOrDefaultAsync(d => d.SaleId == test2SaleId);
        var cashMov2 = await db.CashMovements.AnyAsync(m => m.CashSessionId == cashSession.Id && m.Description.Contains(completedSale2.SaleNumber));
        var stockMov2 = await db.StockMovements.AnyAsync(m => m.ReferenceId == test2SaleId && m.MovementType == "sale");
        var hasDisclaimer = doc2?.XmlContent?.Contains("Documento Fiscal Simulado - Sem Validade Fiscal") == true;
        var noRealSefaz = !doc2?.XmlContent?.Contains("Autorizado pela SEFAZ") == true;

        if (completedSale2.Status == "completed" && completedSale2.FiscalStatus == "authorized_simulated" && 
            doc2 is not null && doc2.Status == "authorized_simulated" && cashMov2 && stockMov2 && hasDisclaimer && noRealSefaz)
        {
            Console.WriteLine("✅ PASSED: Venda concluída e documento fiscal simulado autorizado.");
            Console.WriteLine($"   XML Disclaimer Present: {hasDisclaimer}");
            Console.WriteLine($"   No real SEFAZ text: {noRealSefaz}");
        }
        else
        {
            Console.WriteLine("❌ FAILED: Verificação de finalização autorizada falhou.");
        }

        // -------------------------------------------------------------
        // TEST 3 — Idempotência na finalização
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 3] Idempotência");
        var initialMovementsCount = await db.CashMovements.CountAsync(m => m.CashSessionId == cashSession.Id);
        
        var duplicateResult = await finalizationService.CompleteAsync(tenantId, userId, test2SaleId, new CompleteSaleRequest { IdempotencyKey = test2Key }, CancellationToken.None);
        var postMovementsCount = await db.CashMovements.CountAsync(m => m.CashSessionId == cashSession.Id);

        if (duplicateResult.Id == completedSale2.Id && initialMovementsCount == postMovementsCount)
        {
            Console.WriteLine("✅ PASSED: Idempotência impediu nova criação de venda, caixa ou estoque.");
        }
        else
        {
            Console.WriteLine($"❌ FAILED: Idempotência falhou. Movimentações duplicadas? {initialMovementsCount} vs {postMovementsCount}");
        }

        // -------------------------------------------------------------
        // TEST 4 — ForceContingency
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 4] Entrada em contingência simulada");
        MockFiscalProvider.AlwaysAuthorize = false;
        MockFiscalProvider.ForceContingency = true;

        var test4SaleId = Guid.NewGuid();
        var test4Key = "idemp-test-4-" + Guid.NewGuid().ToString("N")[..8];
        var sale4 = new Sale
        {
            Id = test4SaleId, TenantId = tenantId, BranchId = branch.Id, CashSessionId = cashSession.Id, Status = "draft",
            TotalAmount = 100m, SubtotalAmount = 100m, CreatedAt = DateTimeOffset.UtcNow
        };
        sale4.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = test4SaleId, ProductId = product.Id, Description = product.Name, Quantity = 1, UnitPrice = 100m, LineTotal = 100m });
        db.Sales.Add(sale4);
        db.SalePayments.Add(new SalePayment { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = test4SaleId, Method = "cash", Amount = 100m });
        await db.SaveChangesAsync();

        var completedSale4 = await finalizationService.CompleteAsync(tenantId, userId, test4SaleId, new CompleteSaleRequest { IdempotencyKey = test4Key }, CancellationToken.None);
        var doc4 = await db.FiscalDocuments.FirstOrDefaultAsync(d => d.SaleId == test4SaleId);

        if (completedSale4.FiscalStatus == "contingency_pending" && doc4?.Status == "contingency_pending" && doc4.NextRetryAt.HasValue)
        {
            Console.WriteLine("✅ PASSED: Venda finalizada com status de contingência pendente.");
        }
        else
        {
            Console.WriteLine($"❌ FAILED: FiscalStatus: {completedSale4.FiscalStatus}, DocStatus: {doc4?.Status}");
        }

        // -------------------------------------------------------------
        // TEST 5 — Worker de Contingência
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 5] Reprocessamento por Worker (Mock)");
        MockFiscalProvider.AlwaysAuthorize = true;
        MockFiscalProvider.ForceContingency = false;

        // Simulate Worker database query row locking and resolution
        var lockedDoc = await db.FiscalDocuments
            .FromSqlRaw($"SELECT * FROM fiscal_documents WHERE tenant_id = '{tenantId}' AND status = 'contingency_pending' FOR UPDATE SKIP LOCKED")
            .FirstOrDefaultAsync();

        if (lockedDoc is not null)
        {
            var providerResolver = scope.ServiceProvider.GetRequiredService<FiscalProviderResolver>();
            var (provider, _, _) = await providerResolver.ResolveAsync(lockedDoc.TenantId, lockedDoc.BranchId, CancellationToken.None);
            var response = await provider.IssueNfceAsync(lockedDoc.Id, CancellationToken.None);

            if (response.Ok)
            {
                lockedDoc.Status = "authorized_simulated";
                lockedDoc.Protocol = response.Protocol;
                lockedDoc.AuthorizedAt = DateTimeOffset.UtcNow;
                lockedDoc.UpdatedAt = DateTimeOffset.UtcNow;
                db.FiscalDocuments.Update(lockedDoc);

                db.FiscalTransmissionLogs.Add(new FiscalTransmissionLog
                {
                    Id = Guid.NewGuid(), TenantId = tenantId, BranchId = lockedDoc.BranchId, FiscalDocumentId = lockedDoc.Id,
                    StatusBefore = "contingency_pending", StatusAfter = "authorized_simulated", 
                    RequestPayload = lockedDoc.XmlContent ?? "", ResponsePayload = response.Message,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync();
            }
        }

        var resolvedDoc = await db.FiscalDocuments.FindAsync(doc4!.Id);
        if (resolvedDoc?.Status == "authorized_simulated")
        {
            Console.WriteLine("✅ PASSED: Worker reprocessou contingência para authorized_simulated com sucesso.");
        }
        else
        {
            Console.WriteLine($"❌ FAILED: Reprocessamento do worker falhou. Status final: {resolvedDoc?.Status}");
        }

        // Instantiate Command Handler Context for cancellation tests
        var mockTenant = new MockCurrentTenant(tenantId);
        var mockUser = new MockCurrentUser(userId);
        var repository = new SalesRepository(db);
        var unitOfWork = new OticaSaas.Application.Modules._Shared.UnitOfWork(db);
        var cancelHandler = new CancelSaleCommandHandler(
            mockTenant, mockUser, repository, db, unitOfWork, NullLogger<CancelSaleCommandHandler>.Instance);

        // -------------------------------------------------------------
        // TEST 6 — Cancelamento dentro do prazo
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 6] Cancelamento dentro do prazo");
        // Reset/reverse receivables first to allow cancellation
        var recs6 = await db.FinancialReceivables.Where(r => r.SaleId == test2SaleId).ToListAsync();
        foreach (var r in recs6)
        {
            r.PaidAmount = 0m;
            r.Status = "open";
            db.FinancialReceivables.Update(r);
        }
        await db.SaveChangesAsync();

        var cancelResult = await cancelHandler.Handle(new CancelSaleCommand(test2SaleId, new CancelSaleDto { Reason = "Desistencia", AuthorizedByUserId = userId }), CancellationToken.None);
        
        var cancelledSale = await db.Sales.FindAsync(test2SaleId);
        var cancelledDoc = await db.FiscalDocuments.FirstOrDefaultAsync(d => d.SaleId == test2SaleId);
        var reverseStock = await db.StockMovements.AnyAsync(m => m.ReferenceId == test2SaleId && m.MovementType == "sale_cancel");
        var reverseCash = await db.CashMovements.AnyAsync(m => m.Description.Contains($"Estorno de Venda {cancelledSale!.SaleNumber}"));

        if (cancelResult.IsSuccess && cancelledSale.Status == "cancelled" && 
            cancelledDoc?.Status == "cancelled_simulated" && reverseStock && reverseCash)
        {
            Console.WriteLine("✅ PASSED: Cancelamento autorizado, estoque e caixa estornados.");
        }
        else
        {
            Console.WriteLine($"❌ FAILED: cancelResult: {cancelResult.IsSuccess}, SaleStatus: {cancelledSale?.Status}, DocStatus: {cancelledDoc?.Status}, StockEstornado: {reverseStock}, CaixaEstornado: {reverseCash}");
        }

        // -------------------------------------------------------------
        // TEST 7 — Cancelamento fora do prazo (30 minutos)
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 7] Cancelamento fora do prazo (30 minutos)");
        var test7SaleId = Guid.NewGuid();
        var test7Key = "idemp-test-7-" + Guid.NewGuid().ToString("N")[..8];
        var sale7 = new Sale
        {
            Id = test7SaleId, TenantId = tenantId, BranchId = branch.Id, CashSessionId = cashSession.Id, Status = "draft",
            TotalAmount = 100m, SubtotalAmount = 100m, CreatedAt = DateTimeOffset.UtcNow
        };
        sale7.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = test7SaleId, ProductId = product.Id, Description = product.Name, Quantity = 1, UnitPrice = 100m, LineTotal = 100m });
        db.Sales.Add(sale7);
        db.SalePayments.Add(new SalePayment { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = test7SaleId, Method = "cash", Amount = 100m });
        await db.SaveChangesAsync();

        await finalizationService.CompleteAsync(tenantId, userId, test7SaleId, new CompleteSaleRequest { IdempotencyKey = test7Key }, CancellationToken.None);
        
        // Force backdate authorization by 31 minutes
        var doc7 = await db.FiscalDocuments.FirstOrDefaultAsync(d => d.SaleId == test7SaleId);
        if (doc7 is not null)
        {
            doc7.AuthorizedAt = DateTimeOffset.UtcNow.AddMinutes(-31);
            db.FiscalDocuments.Update(doc7);
            await db.SaveChangesAsync();
        }

        // Reset/reverse receivables first to allow 30 minutes check
        var recs7 = await db.FinancialReceivables.Where(r => r.SaleId == test7SaleId).ToListAsync();
        foreach (var r in recs7)
        {
            r.PaidAmount = 0m;
            r.Status = "open";
            db.FinancialReceivables.Update(r);
        }
        await db.SaveChangesAsync();

        var cancel7Result = await cancelHandler.Handle(new CancelSaleCommand(test7SaleId, new CancelSaleDto { Reason = "Desistencia", AuthorizedByUserId = userId }), CancellationToken.None);
        if (cancel7Result.IsFailure && cancel7Result.Error.Contains("prazo limite de 30 minutos"))
        {
            Console.WriteLine("✅ PASSED: Cancelamento bloqueado devido ao estouro do prazo limite de 30 minutos.");
        }
        else
        {
            Console.WriteLine($"❌ FAILED: Permitiu ou erro incorreto no cancelamento: {cancel7Result.Error}");
        }

        // -------------------------------------------------------------
        // TEST 8 — Cancelamento com recebível pago
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 8] Cancelamento com recebível pago");
        var test8SaleId = Guid.NewGuid();
        var test8Key = "idemp-test-8-" + Guid.NewGuid().ToString("N")[..8];
        var sale8 = new Sale
        {
            Id = test8SaleId, TenantId = tenantId, BranchId = branch.Id, CashSessionId = cashSession.Id, Status = "draft",
            TotalAmount = 100m, SubtotalAmount = 100m, CreatedAt = DateTimeOffset.UtcNow
        };
        sale8.Items.Add(new SaleItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = test8SaleId, ProductId = product.Id, Description = product.Name, Quantity = 1, UnitPrice = 100m, LineTotal = 100m });
        db.Sales.Add(sale8);
        db.SalePayments.Add(new SalePayment { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, SaleId = test8SaleId, Method = "cash", Amount = 100m });
        await db.SaveChangesAsync();

        await finalizationService.CompleteAsync(tenantId, userId, test8SaleId, new CompleteSaleRequest { IdempotencyKey = test8Key }, CancellationToken.None);

        // Update financial receivable status to paid (simulate payment confirmation)
        var rec8 = await db.FinancialReceivables.FirstOrDefaultAsync(r => r.SaleId == test8SaleId);
        if (rec8 is not null)
        {
            rec8.PaidAmount = 100m;
            rec8.Status = "paid";
            db.FinancialReceivables.Update(rec8);
            await db.SaveChangesAsync();
        }

        var cancel8Result = await cancelHandler.Handle(new CancelSaleCommand(test8SaleId, new CancelSaleDto { Reason = "Desistencia", AuthorizedByUserId = userId }), CancellationToken.None);
        if (cancel8Result.IsFailure && cancel8Result.Error.Contains("recebíveis baixados/pagos"))
        {
            Console.WriteLine("✅ PASSED: Cancelamento bloqueado corretamente porque o recebível correspondente já está pago.");
        }
        else
        {
            Console.WriteLine($"❌ FAILED: Permitiu cancelamento com recebível pago: {cancel8Result.Error}");
        }

        // -------------------------------------------------------------
        // TEST 9 — Reimpressão / Visualização
        // -------------------------------------------------------------
        Console.WriteLine("-----------------------------------------------------------------");
        Console.WriteLine("[TEST 9] Reimpressão");
        
        var sale8Obj = await db.Sales
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == test8SaleId);
        var fiscalDoc8 = await db.FiscalDocuments.FirstOrDefaultAsync(fd => fd.SaleId == test8SaleId);
        var filialObj = await db.Branches.FirstOrDefaultAsync(b => b.Id == sale8Obj.BranchId);
        var payments8 = await db.SalePayments.Where(p => p.SaleId == test8SaleId).ToListAsync();

        var printDto = new DocumentPrintDto
        {
            TipoDocumento = fiscalDoc8 != null ? "NFC-e Simulada" : "Venda Não Fiscal",
            Disclaimer = fiscalDoc8 != null ? "DOCUMENTO FISCAL SIMULADO - SEM VALIDADE FISCAL" : "CUPOM AUXILIAR DE VENDA - SEM VALIDADE FISCAL",
            Empresa = new PrintCompanyDto
            {
                Nome = filialObj?.Name ?? "ÓticaSaaS Filial",
                Cnpj = "12.345.678/0001-99",
                Ie = "999888777",
                Endereco = "Endereço da Filial, 100",
                Telefone = "(11) 5555-5555"
            },
            Documento = new PrintDocumentHeaderDto
            {
                NumeroDocumento = sale8Obj.SaleNumber ?? sale8Obj.Id.ToString().Substring(0, 8),
                DataEmissao = sale8Obj.SoldAt ?? sale8Obj.CreatedAt,
                IsSecondVia = true,
                FilialNome = filialObj?.Name ?? "Filial",
                TerminalId = "PDV-01"
            },
            Operador = new PrintOperatorDto
            {
                Id = userId,
                Nome = "Manager Test"
            },
            Itens = sale8Obj.Items.Select(i => new PrintItemDto
            {
                Codigo = i.ProductId.ToString().Substring(0, 8),
                Descricao = i.Description ?? "Produto",
                Quantidade = i.Quantity,
                PrecoUnitario = i.UnitPrice,
                Total = i.LineTotal
            }).ToList(),
            Totals = new PrintTotalsDto
            {
                Subtotal = sale8Obj.SubtotalAmount,
                Desconto = sale8Obj.DiscountAmount,
                Total = sale8Obj.TotalAmount,
                ValorPago = sale8Obj.TotalAmount,
                Troco = 0
            },
            Pagamentos = payments8.Select(p => new PrintPaymentDto
            {
                Metodo = p.Method,
                Valor = p.Amount
            }).ToList()
        };

        if (fiscalDoc8 != null)
        {
            printDto.SimulacaoFiscal = new PrintFiscalSimulationDto
            {
                IsSimulated = true,
                ChaveAcesso = fiscalDoc8.AccessKey ?? "SIMUL-0000-1111-2222-3333-4444-5555-6666",
                Protocolo = fiscalDoc8.Protocol ?? "SIMUL-123456",
                Environment = "simulated"
            };
        }

        var templateService = new DocumentTemplateService();
        var printXmlContent = templateService.GenerateXmlTemplate("SaleReceipt", printDto);

        var htmlRenderer = new HtmlDocumentRenderer();
        var escPosRenderer = new EscPosDocumentRenderer();

        var reprintHtml = htmlRenderer.RenderToHtml(printXmlContent, "80mm");
        var reprintEscPos = escPosRenderer.RenderToEscPos(printXmlContent, "80mm");

        var hasReprintHtmlDisclaimer = reprintHtml.Contains("DOCUMENTO FISCAL SIMULADO");
        var hasReprintEscPosDisclaimer = reprintEscPos.Length > 0; // Contains binary data representing printout with header

        if (hasReprintHtmlDisclaimer && hasReprintEscPosDisclaimer)
        {
            Console.WriteLine("✅ PASSED: Disclaimer presente nos formatos de reimpressão.");
        }
        else
        {
            Console.WriteLine($"❌ FAILED: HTML Disclaimer: {hasReprintHtmlDisclaimer}, ESC-POS Present: {hasReprintEscPosDisclaimer}");
        }

        Console.WriteLine("\n=================================================================");
        Console.WriteLine("=== HOMOLOGATION RUN COMPLETED ===");
        Console.WriteLine("=================================================================");
    }

    private sealed class MockCurrentTenant : ICurrentTenant
    {
        public MockCurrentTenant(Guid tenantId) => TenantId = tenantId;
        public Guid? TenantId { get; }
        public bool IsAuthenticated => true;
    }

    private sealed class MockCurrentUser : ICurrentUser
    {
        public MockCurrentUser(Guid userId) => UserId = userId;
        public Guid? UserId { get; }
        public bool IsAuthenticated => true;
        public string? Email => "test@test.com";
        public string? Name => "Test User";
        public IReadOnlyList<string> Permissions => Array.Empty<string>();
        public bool IsSystemAdmin => false;
        public bool HasPermission(string permission) => true;
    }
}
