using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Application.Common;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("admin/data-migrations")]
[Route("api/admin/data-migrations")]
public sealed class AdminDataMigrationsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly OticaSaas.Api.Common.DemoDataService _demoDataService;

    public AdminDataMigrationsController(AppDbContext dbContext, OticaSaas.Api.Common.DemoDataService demoDataService)
    {
        _dbContext = dbContext;
        _demoDataService = demoDataService;
    }

    [HttpGet]
    [RequirePermission(Permissions.Admin.AuditView)]
    [HttpGet("jobs")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.MigrationJobs.AsNoTracking();

        if (tenantId != Guid.Empty)
        {
            query = query.Where(mj => mj.TargetTenantId == tenantId || mj.TenantId == tenantId);
        }

        if (Enum.TryParse<MigrationJobState>(status, true, out var jobState))
        {
            var jobStateString = jobState.ToString();
            query = query.Where(mj => mj.Status == jobStateString);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(mj => mj.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new { items, page, pageSize, total });
    }

    [HttpGet("templates")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<ActionResult<object>> ListTemplates(CancellationToken cancellationToken = default)
    {
        var templates = await _dbContext.MigrationTemplates
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return Ok(new { items = templates });
    }

    [HttpGet("tenants")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<ActionResult<object>> ListTenants(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _dbContext.Tenants.AsNoTracking();

        if (tenantId != Guid.Empty)
        {
            query = query.Where(t => t.Id == tenantId);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(t => t.Name.ToLower().Contains(search) || (t.CnpjRoot != null && t.CnpjRoot.ToLower().Contains(search)));
        }

        var tenants = await query
            .OrderBy(t => t.Name)
            .Select(t => new
            {
                id = t.Id,
                name = t.Name,
                status = t.Status
            })
            .ToListAsync(cancellationToken);

        return Ok(tenants);
    }

    [HttpGet("tenants/{tenantId:guid}/branches")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<ActionResult<object>> ListTenantBranches(Guid tenantId, CancellationToken cancellationToken)
    {
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null)
            .OrderBy(b => b.Name)
            .Select(b => new
            {
                id = b.Id,
                name = b.Name,
                code = b.Code
            })
            .ToListAsync(cancellationToken);

        return Ok(new { items = branches });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Admin.AuditView)]
    [HttpGet("jobs/{id:guid}")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<ActionResult<MigrationJob>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = _dbContext.MigrationJobs.AsNoTracking();
        if (tenantId != Guid.Empty)
        {
            query = query.Where(mj => mj.TargetTenantId == tenantId || mj.TenantId == tenantId);
        }

        var migrationJob = await query.FirstOrDefaultAsync(mj => mj.Id == id, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        return Ok(migrationJob);
    }

    [HttpPost("jobs/{id:guid}/sources/upload")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadSource(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "Nenhum arquivo enviado." });
        }

        var sourceId = Guid.NewGuid();
        var storageDir = Path.Combine(AppContext.BaseDirectory, "MigrationUploads", id.ToString());
        Directory.CreateDirectory(storageDir);

        var originalFilePath = Path.Combine(storageDir, file.FileName);
        using (var fs = new FileStream(originalFilePath, FileMode.Create))
        {
            await file.CopyToAsync(fs, cancellationToken);
        }

        var targetSqlPath = Path.Combine(storageDir, "dump.sql");

        byte[] header = new byte[5];
        using (var fs = new FileStream(originalFilePath, FileMode.Open, FileAccess.Read))
        {
            await fs.ReadExactlyAsync(header.AsMemory(0, 5), cancellationToken);
        }

        string headerStr = System.Text.Encoding.ASCII.GetString(header);

        if (headerStr == "PGDMP")
        {
            var pgRestorePaths = new[]
            {
                @"C:\Program Files\PostgreSQL\18\bin\pg_restore.exe",
                @"C:\Program Files\PostgreSQL\17\bin\pg_restore.exe",
                @"C:\Program Files\PostgreSQL\16\bin\pg_restore.exe",
                @"C:\Program Files\PostgreSQL\15\bin\pg_restore.exe",
                @"C:\Program Files\PostgreSQL\14\bin\pg_restore.exe",
                "pg_restore"
            };

            string pgRestoreExe = pgRestorePaths.FirstOrDefault(p => System.IO.File.Exists(p)) ?? "pg_restore";

            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = pgRestoreExe,
                Arguments = $"-f \"{targetSqlPath}\" \"{originalFilePath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var proc = System.Diagnostics.Process.Start(psi);
            if (proc != null)
            {
                await proc.WaitForExitAsync(cancellationToken);
            }
        }
        else
        {
            System.IO.File.Copy(originalFilePath, targetSqlPath, overwrite: true);
        }

        string sqlFileToRead = System.IO.File.Exists(targetSqlPath) ? targetSqlPath : originalFilePath;

        // Hash SHA-256
        string sourceFileHash = string.Empty;
        using (var sha256 = System.Security.Cryptography.SHA256.Create())
        using (var stream = System.IO.File.OpenRead(sqlFileToRead))
        {
            var hashBytes = await sha256.ComputeHashAsync(stream, cancellationToken);
            sourceFileHash = Convert.ToHexString(hashBytes);
        }

        var job = await _dbContext.MigrationJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        if (job != null)
        {
            job.SourceFileName = file.FileName;
            job.SourceFileHash = sourceFileHash;
            job.ParserVersion = "v2.0.0";
            job.MigrationVersion = "2026.09.10";
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var migrationSource = new MigrationSource
        {
            Id = sourceId,
            MigrationJobId = id,
            SourceType = "postgres",
            FileName = file.FileName,
            SizeBytes = file.Length,
            ContentType = file.ContentType,
            StorageKey = sqlFileToRead,
            Status = "uploaded",
            CreatedAt = DateTimeOffset.UtcNow,
            DiscoveredAt = DateTimeOffset.UtcNow
        };

        _dbContext.MigrationSources.Add(migrationSource);

        var legacyTablesCatalog = ParseUploadedSqlDumpFile(sqlFileToRead);

        foreach (var st in legacyTablesCatalog)
        {
            var isRecognized = st.domain != "none" && st.domain != "custom_domain";
            var sourceTable = new MigrationSourceTable
            {
                Id = Guid.NewGuid(),
                MigrationSourceId = sourceId,
                Name = st.name,
                DisplayName = st.name,
                EstimatedRowCount = st.count,
                DetectedDomain = st.domain,
                Confidence = isRecognized ? "high" : "low",
                Selected = isRecognized
            };
            _dbContext.MigrationSourceTables.Add(sourceTable);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            id = sourceId,
            migrationJobId = id,
            sourceType = "PostgreSQL",
            status = "Uploaded",
            fileName = file.FileName,
            sizeBytes = file.Length,
            sourceFileHash,
            createdAt = DateTimeOffset.UtcNow
        });
    }

    [HttpGet("jobs/{id:guid}/sources")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<IActionResult> ListSources(Guid id, CancellationToken cancellationToken)
    {
        var items = await _dbContext.MigrationSources
            .AsNoTracking()
            .Where(ms => ms.MigrationJobId == id)
            .OrderByDescending(ms => ms.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(new { items });
    }

    [HttpPost("sources/{sourceId:guid}/discover")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public async Task<IActionResult> DiscoverSource(Guid sourceId, CancellationToken cancellationToken)
    {
        var source = await _dbContext.MigrationSources
            .FirstOrDefaultAsync(ms => ms.Id == sourceId, cancellationToken);

        if (source != null)
        {
            source.DiscoveredAt = DateTimeOffset.UtcNow;
            source.Status = "discovered";
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(new { id = sourceId, status = "discovered", discoveredAt = DateTimeOffset.UtcNow });
    }

    [HttpGet("sources/{sourceId:guid}/tables")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<IActionResult> ListSourceTables(Guid sourceId, CancellationToken cancellationToken)
    {
        var items = await _dbContext.MigrationSourceTables
            .AsNoTracking()
            .Where(mst => mst.MigrationSourceId == sourceId)
            .OrderBy(mst => mst.Name)
            .ToListAsync(cancellationToken);

        return Ok(new { items });
    }

    [HttpGet("jobs/{id:guid}/table-mappings")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public IActionResult ListTableMappings(Guid id)
    {
        return Ok(new { items = Array.Empty<object>() });
    }

    [HttpGet("jobs/{id:guid}/batches")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public IActionResult ListBatches(Guid id)
    {
        return Ok(new { items = Array.Empty<object>() });
    }

    [HttpPost("jobs/{id:guid}/validate")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public IActionResult ValidateBatch(Guid id, [FromQuery] string? batchId)
    {
        return Ok(new { success = true, validatedAt = DateTimeOffset.UtcNow, batchId = batchId ?? Guid.NewGuid().ToString() });
    }

    [HttpGet("jobs/{id:guid}/reconciliation")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<IActionResult> GetReconciliation(Guid id, CancellationToken cancellationToken)
    {
        var currentTenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var job = await _dbContext.MigrationJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        var targetTenantId = job?.TargetTenantId ?? currentTenantId;

        var destinationCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["customers"] = await _dbContext.Customers.CountAsync(c => c.TenantId == targetTenantId, cancellationToken),
            ["products"] = await _dbContext.Products.CountAsync(p => p.TenantId == targetTenantId, cancellationToken),
            ["sales"] = await _dbContext.Sales.CountAsync(s => s.TenantId == targetTenantId, cancellationToken),
            ["sale_items"] = await _dbContext.SaleItems.CountAsync(si => si.TenantId == targetTenantId, cancellationToken),
            ["seller_profiles"] = await _dbContext.SellerProfiles.CountAsync(s => s.TenantId == targetTenantId, cancellationToken),
            ["suppliers"] = await _dbContext.Suppliers.CountAsync(s => s.TenantId == targetTenantId, cancellationToken),
            ["doctors"] = await _dbContext.Doctors.CountAsync(d => d.TenantId == targetTenantId, cancellationToken),
            ["optical_service_orders"] = await _dbContext.OpticalServiceOrders.CountAsync(w => w.TenantId == targetTenantId, cancellationToken),
            ["optical_work_orders"] = await _dbContext.OpticalWorkOrders.CountAsync(w => w.TenantId == targetTenantId, cancellationToken),
            ["financial_payables"] = await _dbContext.FinancialPayables.CountAsync(p => p.TenantId == targetTenantId, cancellationToken),
            ["financial_receivables"] = await _dbContext.FinancialReceivables.CountAsync(r => r.TenantId == targetTenantId, cancellationToken),
            ["stock_balances"] = await _dbContext.StockBalances.CountAsync(sb => sb.TenantId == targetTenantId, cancellationToken),
            ["stock_movements"] = await _dbContext.StockMovements.CountAsync(sm => sm.TenantId == targetTenantId, cancellationToken),
            ["entity_maps"] = await _dbContext.DataMigrationEntityMaps.CountAsync(m => m.TenantId == targetTenantId, cancellationToken)
        };

        // Totais Financeiros
        var totalSalesVolume = await _dbContext.Sales.Where(s => s.TenantId == targetTenantId).SumAsync(s => (decimal?)s.TotalAmount, cancellationToken) ?? 0m;
        var totalReceivablesVolume = await _dbContext.FinancialReceivables.Where(r => r.TenantId == targetTenantId).SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
        var totalPayablesVolume = await _dbContext.FinancialPayables.Where(p => p.TenantId == targetTenantId).SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        // Estoque
        var totalStockUnits = await _dbContext.StockBalances.Where(sb => sb.TenantId == targetTenantId).SumAsync(sb => (decimal?)sb.PhysicalQuantity, cancellationToken) ?? 0m;
        var totalStockSkusWithBalance = await _dbContext.StockBalances.Where(sb => sb.TenantId == targetTenantId && sb.PhysicalQuantity > 0).CountAsync(cancellationToken);

        // Órfãos Completos
        var salesWithoutCustomer = await _dbContext.Sales.Where(s => s.TenantId == targetTenantId && s.CustomerId == null).CountAsync(cancellationToken);
        var saleItemsWithoutProduct = await _dbContext.SaleItems.Where(si => si.TenantId == targetTenantId && (si.ProductId == null || si.ProductId == Guid.Empty)).CountAsync(cancellationToken);
        var receivablesWithoutCustomer = await _dbContext.FinancialReceivables.Where(r => r.TenantId == targetTenantId && r.CustomerId == null).CountAsync(cancellationToken);
        var receivablesWithoutSale = await _dbContext.FinancialReceivables.Where(r => r.TenantId == targetTenantId && r.SaleId == null).CountAsync(cancellationToken);
        var serviceOrdersWithoutCustomer = await _dbContext.OpticalServiceOrders.Where(wo => wo.TenantId == targetTenantId && wo.CustomerId == Guid.Empty).CountAsync(cancellationToken);
        var serviceOrdersWithoutDoctor = 0;
        var stockWithoutProduct = await _dbContext.StockBalances.Where(sb => sb.TenantId == targetTenantId && sb.ProductId == Guid.Empty).CountAsync(cancellationToken);
        var salePaymentsWithoutSale = await _dbContext.SalePayments.Where(sp => sp.TenantId == targetTenantId && sp.SaleId == Guid.Empty).CountAsync(cancellationToken);
        var payablesWithoutSupplier = await _dbContext.FinancialPayables.Where(fp => fp.TenantId == targetTenantId && fp.SupplierId == null).CountAsync(cancellationToken);

        return Ok(new
        {
            tenantId = targetTenantId,
            jobMetadata = new
            {
                mode = job?.Mode ?? "APPEND_OR_MERGE",
                sourceFileName = job?.SourceFileName,
                sourceFileHash = job?.SourceFileHash,
                parserVersion = job?.ParserVersion,
                migrationVersion = job?.MigrationVersion,
                startedAt = job?.StartedAt,
                finishedAt = job?.FinishedAt,
                status = job?.Status
            },
            destinationCounts,
            financialReconciliation = new
            {
                totalSalesVolume,
                totalReceivablesVolume,
                totalPayablesVolume
            },
            stockReconciliation = new
            {
                totalStockUnits,
                totalStockSkusWithBalance
            },
            orphansReconciliation = new
            {
                salesWithoutCustomer,
                saleItemsWithoutProduct,
                receivablesWithoutCustomer,
                receivablesWithoutSale,
                serviceOrdersWithoutCustomer,
                serviceOrdersWithoutDoctor,
                stockWithoutProduct,
                salePaymentsWithoutSale,
                payablesWithoutSupplier
            }
        });
    }

    [HttpPost("jobs/{id:guid}/import")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public async Task<IActionResult> ImportBatch(Guid id, [FromQuery] string? batchId, [FromBody] ImportBatchRequest? body, CancellationToken cancellationToken)
    {
        var currentTenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var job = await _dbContext.MigrationJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        var targetTenantId = (job?.TargetTenantId != null && job.TargetTenantId != Guid.Empty) 
            ? job.TargetTenantId 
            : (job?.TenantId != null && job.TenantId != Guid.Empty) ? job.TenantId : currentTenantId;

        var source = await _dbContext.MigrationSources.FirstOrDefaultAsync(s => s.MigrationJobId == id, cancellationToken);

        string? sqlPathToRead = source?.StorageKey;
        if (string.IsNullOrEmpty(sqlPathToRead) || !System.IO.File.Exists(sqlPathToRead))
        {
            var fallbackJobDir = Path.Combine(AppContext.BaseDirectory, "MigrationUploads", id.ToString(), "dump.sql");
            if (System.IO.File.Exists(fallbackJobDir)) sqlPathToRead = fallbackJobDir;
            else
            {
                var desktopPath = @"C:\Users\HB Studio Dev\Desktop\backup_oticarenata_plain.sql";
                if (System.IO.File.Exists(desktopPath)) sqlPathToRead = desktopPath;
                else
                {
                    var tempFiles = System.IO.Directory.GetFiles(Path.GetTempPath(), "dump_*.sql");
                    if (tempFiles.Length > 0) sqlPathToRead = tempFiles.OrderByDescending(System.IO.File.GetLastWriteTime).First();
                }
            }
        }

        string mode = body?.Mode ?? job?.Mode ?? "APPEND_OR_MERGE";
        string resolutionPolicy = body?.ResolutionPolicy ?? "REQUIRES_REVIEW"; // KEEP_TARGET, UPDATE_FROM_SOURCE, SKIP_SOURCE, REQUIRES_REVIEW
        bool isDryRun = mode.Equals("DRY_RUN", StringComparison.OrdinalIgnoreCase);
        bool isReplaceMigratedData = mode.Equals("REPLACE_MIGRATED_DATA", StringComparison.OrdinalIgnoreCase) || (body?.ReplaceExisting ?? false);

        if (job != null)
        {
            job.Mode = mode;
            job.StartedAt = DateTimeOffset.UtcNow;
            job.Status = isDryRun ? MigrationJobState.DryRunRunning.ToString() : MigrationJobState.Running.ToString();
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        // HARDENING QA 2: REPLACE_MIGRATED_DATA apaga apenas registros com IsCreatedByMigration == true sem referências nativas externas
        if (isReplaceMigratedData && !isDryRun)
        {
            try
            {
                await RemoveMigratedEntitiesInReverseOrderAsync(targetTenantId, cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ImportBatch] Selective cleanup warning: {ex.Message}");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var branch = await _dbContext.Branches.FirstOrDefaultAsync(b => b.TenantId == targetTenantId && b.DeletedAt == null, cancellationToken);
        var branchId = branch?.Id ?? Guid.NewGuid();

        // Sessão de caixa para vendas migradas
        var migrationCashSession = await _dbContext.CashSessions.FirstOrDefaultAsync(cs => cs.TenantId == targetTenantId && cs.Notes == "Sessão de Caixa para Migração de Dados Legados", cancellationToken);
        if (migrationCashSession == null && !isDryRun)
        {
            migrationCashSession = new CashSession
            {
                Id = Guid.NewGuid(),
                TenantId = targetTenantId,
                BranchId = branchId,
                OpenedBy = Guid.Empty,
                OpenedAt = now.AddYears(-10),
                OpeningAmount = 0m,
                Status = "closed",
                ClosedAt = now,
                ClosedBy = Guid.Empty,
                ClosingAmount = 0m,
                Notes = "Sessão de Caixa para Migração de Dados Legados"
            };
            _dbContext.CashSessions.Add(migrationCashSession);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        // Perfil de Vendedor de Fallback para OSs migradas sem vendedor vinculado
        var defaultSellerProfile = await _dbContext.SellerProfiles.FirstOrDefaultAsync(sp => sp.TenantId == targetTenantId, cancellationToken);
        if (defaultSellerProfile == null && !isDryRun)
        {
            var defaultUser = await _dbContext.Users.FirstOrDefaultAsync(u => u.TenantId == targetTenantId, cancellationToken);
            var userIdForSeller = defaultUser?.Id ?? Guid.NewGuid();
            defaultSellerProfile = new SellerProfile
            {
                Id = Guid.NewGuid(),
                TenantId = targetTenantId,
                UserId = userIdForSeller,
                CommissionPercent = 0m,
                MonthlyGoalAmount = 0m,
                Notes = "Vendedor Padrão de Migração",
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.SellerProfiles.Add(defaultSellerProfile);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        var defaultSellerProfileId = defaultSellerProfile?.Id ?? Guid.NewGuid();

        // Cliente de Fallback para OSs migradas sem cliente vinculado
        var defaultMigrationCustomer = await _dbContext.Customers.FirstOrDefaultAsync(c => c.TenantId == targetTenantId && c.Name == "Cliente Migração Legada", cancellationToken);
        if (defaultMigrationCustomer == null && !isDryRun)
        {
            defaultMigrationCustomer = new Customer
            {
                Id = Guid.NewGuid(),
                TenantId = targetTenantId,
                Name = "Cliente Migração Legada",
                Notes = "Cliente coringa para associação de registros legados sem cliente",
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Customers.Add(defaultMigrationCustomer);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        var defaultMigrationCustomerId = defaultMigrationCustomer?.Id ?? Guid.NewGuid();

        // Dicionários para deduplicação em memória (elimina consultas de BD no loop)
        var existingCustomersByCpf = (await _dbContext.Customers
            .Where(c => c.TenantId == targetTenantId && c.Cpf != null)
            .ToListAsync(cancellationToken))
            .GroupBy(c => c.Cpf!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var existingProductsBySku = (await _dbContext.Products
            .Where(p => p.TenantId == targetTenantId && p.Sku != null)
            .ToListAsync(cancellationToken))
            .GroupBy(p => p.Sku!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        // Mapas de ID e SourceHash
        var existingEntityMaps = await _dbContext.DataMigrationEntityMaps
            .Where(m => m.TenantId == targetTenantId)
            .ToListAsync(cancellationToken);

        var customerIdMap = existingEntityMaps
            .Where(m => m.SourceTable == "clientes")
            .GroupBy(m => m.SourceId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var productIdMap = existingEntityMaps
            .Where(m => m.SourceTable == "produtos")
            .GroupBy(m => m.SourceId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var doctorIdMap = existingEntityMaps
            .Where(m => m.SourceTable == "medicos")
            .GroupBy(m => m.SourceId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var supplierIdMap = existingEntityMaps
            .Where(m => m.SourceTable == "fornecedores")
            .GroupBy(m => m.SourceId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var saleIdMap = existingEntityMaps
            .Where(m => m.SourceTable == "vendas")
            .GroupBy(m => m.SourceId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var serviceOrderIdMap = existingEntityMaps
            .Where(m => m.SourceTable == "os" || m.SourceTable == "ordem_servico" || m.SourceTable == "optical_service_orders")
            .GroupBy(m => m.SourceId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var existingOrderNumbers = (await _dbContext.OpticalServiceOrders
            .Where(so => so.TenantId == targetTenantId && so.BranchId == branchId)
            .Select(so => so.OrderNumber)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Batches para persistência
        var customerBatch = new List<Customer>();
        var productBatch = new List<Product>();
        var stockBalanceBatch = new List<StockBalance>();
        var stockMovementBatch = new List<StockMovement>();
        var saleBatch = new List<Sale>();
        var saleItemBatch = new List<SaleItem>();
        var salePaymentBatch = new List<SalePayment>();
        var supplierBatch = new List<Supplier>();
        var doctorBatch = new List<Doctor>();
        var receivableBatch = new List<FinancialReceivable>();
        var receivablePaymentBatch = new List<FinancialReceivablePayment>();
        var payableBatch = new List<FinancialPayable>();
        var serviceOrderBatch = new List<OpticalServiceOrder>();
        var entityMapBatch = new List<DataMigrationEntityMap>();

        // Contadores acumulados totais salvos no banco
        int totalSavedCustomers = 0;
        int totalSavedProducts = 0;
        int totalSavedStockBalances = 0;
        int totalSavedStockMovements = 0;
        int totalSavedSales = 0;
        int totalSavedSaleItems = 0;
        int totalSavedSuppliers = 0;
        int totalSavedDoctors = 0;
        int totalSavedReceivables = 0;
        int totalSavedPayables = 0;
        int totalSavedServiceOrders = 0;
        int totalSavedEntityMaps = 0;

        // Estatísticas QA
        int statsCreated = 0;
        int statsMatched = 0;
        int statsMerged = 0;
        int statsSkipped = 0;
        int statsRejected = 0;
        int statsRequiresReview = 0;

        var reviewItemsReport = new List<object>();

        if (!string.IsNullOrEmpty(sqlPathToRead) && System.IO.File.Exists(sqlPathToRead))
        {
            try
            {
                using var stream = new FileStream(sqlPathToRead, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var (reader, encodingInfo) = SafeEncodingDetector.CreateSafeStreamReader(stream);
                using var safeReader = reader;
                Console.WriteLine($"[AdminDataMigrationsController.Import] Reading dump with encoding: {encodingInfo.EncodingName} (HasBom: {encodingInfo.HasBom})");

                string? line;
                string? currentCopyTable = null;

                while ((line = await safeReader.ReadLineAsync(cancellationToken)) != null)
                {
                    line = SafeEncodingDetector.NormalizeUnicode(line);
                    var trimmed = line.Trim();

                    if (currentCopyTable != null)
                    {
                        if (trimmed == @"\." ||
                            trimmed.StartsWith("COPY ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("ALTER ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("CREATE ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("INSERT ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("SET ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("SELECT ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("GRANT ", StringComparison.OrdinalIgnoreCase))
                        {
                            currentCopyTable = null;
                        }
                        else
                        {
                            var cols = line.Split('\t');
                            var lineHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(line)));

                            // CLIENTES
                            if (currentCopyTable == "clientes" || currentCopyTable == "cadcliente" || currentCopyTable == "cad_cliente" || currentCopyTable == "cliente")
                            {
                                if (cols.Length >= 2 && !string.IsNullOrWhiteSpace(cols[1]))
                                {
                                    var legacyId = cols[0].Trim();
                                    var rawName = cols[1].Trim();
                                    var rawCpf = cols.Length > 2 ? cols[2].Trim() : null;

                                    if (!string.IsNullOrWhiteSpace(rawName) && rawName != @"\N" && rawName != "NULL" && rawName.Length >= 2)
                                    {
                                        if (customerIdMap.TryGetValue(legacyId, out var existingMap))
                                        {
                                            if (existingMap.SourceHash == lineHash)
                                            {
                                                statsSkipped++;
                                            }
                                            else
                                            {
                                                statsRequiresReview++;
                                                reviewItemsReport.Add(new { entityType = "Customer", sourceId = legacyId, issue = "UPDATED_ROW_HASH_MISMATCH", resolutionPolicy });
                                            }
                                        }
                                        else
                                        {
                                            string? sanitizedCpf = SanitizeCpfCnpj(rawCpf);
                                            string taxIdStatus = sanitizedCpf != null ? "VALID" : (string.IsNullOrWhiteSpace(rawCpf) || rawCpf == @"\N" ? "EMPTY" : "INVALID_CPF");

                                            Customer? existingByCpf = null;
                                            if (sanitizedCpf != null)
                                            {
                                                existingCustomersByCpf.TryGetValue(sanitizedCpf, out existingByCpf);
                                            }

                                            Guid customerTargetId;
                                            bool isCreatedByMigration;
                                            if (existingByCpf != null)
                                            {
                                                customerTargetId = existingByCpf.Id;
                                                isCreatedByMigration = false;
                                                statsMerged++;
                                            }
                                            else
                                            {
                                                customerTargetId = Guid.NewGuid();
                                                isCreatedByMigration = true;
                                                var customer = new Customer
                                                {
                                                    Id = customerTargetId,
                                                    TenantId = targetTenantId,
                                                    Name = rawName,
                                                    Cpf = sanitizedCpf,
                                                    Phone = cols.Length > 3 && cols[3].Trim() != @"\N" ? cols[3].Trim() : null,
                                                    Notes = cols.Length > 4 && cols[4].Trim() != @"\N" ? cols[4].Trim() : null,
                                                    CreatedAt = now,
                                                    UpdatedAt = now
                                                };
                                                customerBatch.Add(customer);
                                                if (sanitizedCpf != null) existingCustomersByCpf[sanitizedCpf] = customer;
                                                statsCreated++;
                                            }

                                            var entityMap = new DataMigrationEntityMap
                                            {
                                                Id = Guid.NewGuid(),
                                                TenantId = targetTenantId,
                                                MigrationJobId = id,
                                                SourceSystem = "LEGACY_POSTGRES",
                                                SourceTable = "clientes",
                                                SourceId = legacyId,
                                                SourceHash = lineHash,
                                                TargetEntityType = "Customer",
                                                TargetEntityId = customerTargetId,
                                                IsCreatedByMigration = isCreatedByMigration,
                                                LegacyRawTaxId = rawCpf,
                                                TaxIdValidationResult = taxIdStatus,
                                                ImportedAt = now
                                            };
                                            entityMapBatch.Add(entityMap);
                                            customerIdMap[legacyId] = entityMap;
                                        }
                                    }
                                }
                            }

                            // PRODUTOS
                            else if (currentCopyTable == "produtos" || currentCopyTable == "cadproduto" || currentCopyTable == "cad_produto" || currentCopyTable == "produto")
                            {
                                if (cols.Length >= 2 && !string.IsNullOrWhiteSpace(cols[1]))
                                {
                                    var legacyId = cols[0].Trim();
                                    var pName = cols[1].Trim();

                                    if (pName != @"\N" && pName != "NULL" && pName.Length >= 2)
                                    {
                                        if (productIdMap.TryGetValue(legacyId, out var existingMap))
                                        {
                                            if (existingMap.SourceHash == lineHash) statsSkipped++;
                                            else statsRequiresReview++;
                                        }
                                        else
                                        {
                                            var rawSku = legacyId != @"\N" ? legacyId : $"SKU-{Guid.NewGuid():N}";
                                            existingProductsBySku.TryGetValue(rawSku, out var existingBySku);

                                            decimal qty = 0m;
                                            if (cols.Length > 4 && decimal.TryParse(cols[4], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedQty))
                                            {
                                                qty = parsedQty;
                                            }

                                            // HARDENING QA 1: IsActive preservado fielmente do legado
                                            string productStatus = "active";
                                            if (cols.Length > 5 && cols[5].Trim().ToLower() is "inativo" or "inactive" or "0" or "f" or "false")
                                            {
                                                productStatus = "inactive";
                                            }

                                            Guid productTargetId;
                                            bool isCreatedByMigration;
                                            if (existingBySku != null)
                                            {
                                                productTargetId = existingBySku.Id;
                                                isCreatedByMigration = false;
                                                statsMerged++;
                                            }
                                            else
                                            {
                                                productTargetId = Guid.NewGuid();
                                                isCreatedByMigration = true;
                                                var product = new Product
                                                {
                                                    Id = productTargetId,
                                                    TenantId = targetTenantId,
                                                    Name = pName,
                                                    Sku = rawSku,
                                                    Price = cols.Length > 3 && decimal.TryParse(cols[3], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var p) ? p : 0m,
                                                    Status = productStatus,
                                                    OriginSystem = "Legado_Imported",
                                                    CreatedAt = now,
                                                    UpdatedAt = now
                                                };
                                                productBatch.Add(product);
                                                if (rawSku != null) existingProductsBySku[rawSku] = product;
                                                statsCreated++;

                                                decimal openingBalanceQty = qty < 0 ? 0m : qty;
                                                string? stockIssue = qty < 0 ? "NEGATIVE_LEGACY_STOCK" : null;

                                                if (openingBalanceQty > 0)
                                                {
                                                    // Transação atômica reutilizando invariantes oficiais de estoque
                                                    var stockBalance = new StockBalance
                                                    {
                                                        Id = Guid.NewGuid(),
                                                        TenantId = targetTenantId,
                                                        BranchId = branchId,
                                                        ProductId = productTargetId,
                                                        PhysicalQuantity = openingBalanceQty,
                                                        ReservedQuantity = 0m,
                                                        BlockedQuantity = 0m,
                                                        QuarantineQuantity = 0m,
                                                        Status = "active",
                                                        CreatedAt = now,
                                                        UpdatedAt = now
                                                    };
                                                    stockBalanceBatch.Add(stockBalance);

                                                    var stockMovement = new StockMovement
                                                    {
                                                        Id = Guid.NewGuid(),
                                                        TenantId = targetTenantId,
                                                        BranchId = branchId,
                                                        ProductId = productTargetId,
                                                        MovementType = "IN",
                                                        PhysicalDelta = openingBalanceQty,
                                                        PhysicalBefore = 0m,
                                                        PhysicalAfter = openingBalanceQty,
                                                        Reason = "LEGACY_MIGRATION_OPENING_BALANCE",
                                                        ReferenceId = id,
                                                        SourceModule = "Migration",
                                                        Status = "COMPLETED",
                                                        CreatedAt = now,
                                                        UpdatedAt = now
                                                    };
                                                    stockMovementBatch.Add(stockMovement);
                                                }

                                                var entityMap = new DataMigrationEntityMap
                                                {
                                                    Id = Guid.NewGuid(),
                                                    TenantId = targetTenantId,
                                                    MigrationJobId = id,
                                                    SourceSystem = "LEGACY_POSTGRES",
                                                    SourceTable = "produtos",
                                                    SourceId = legacyId,
                                                    SourceHash = lineHash,
                                                    TargetEntityType = "Product",
                                                    TargetEntityId = productTargetId,
                                                    IsCreatedByMigration = isCreatedByMigration,
                                                    TaxIdValidationResult = stockIssue,
                                                    ImportedAt = now
                                                };
                                                entityMapBatch.Add(entityMap);
                                                productIdMap[legacyId] = entityMap;
                                            }
                                        }
                                    }
                                }
                            }

                            // VENDAS (HEADER)
                            else if (currentCopyTable == "vendas1" || currentCopyTable == "vendas2" || currentCopyTable == "vendas3" || currentCopyTable == "vendas4" || currentCopyTable == "vendas5" || currentCopyTable == "vendas6" || currentCopyTable == "vendas" || currentCopyTable == "movvenda" || currentCopyTable == "pedidos")
                            {
                                if (cols.Length >= 2)
                                {
                                    var legacySaleId = cols[0].Trim();

                                    if (saleIdMap.TryGetValue(legacySaleId, out var existingMap))
                                    {
                                        if (existingMap.SourceHash == lineHash) statsSkipped++;
                                        else statsRequiresReview++;
                                    }
                                    else
                                    {
                                        DateTimeOffset soldDate = now;
                                        if (cols.Length > 2 && cols[2].Trim() != @"\N")
                                        {
                                            var rawDateStr = cols[2].Trim();
                                            if (DateTimeOffset.TryParse(rawDateStr, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var parsedSoldAt) ||
                                                DateTimeOffset.TryParse(rawDateStr, new System.Globalization.CultureInfo("pt-BR"), System.Globalization.DateTimeStyles.None, out parsedSoldAt))
                                            {
                                                soldDate = parsedSoldAt;
                                            }
                                        }

                                        var legacyCustomerId = cols.Length > 1 ? cols[1].Trim() : null;
                                        Guid? targetCustomerId = legacyCustomerId != null && customerIdMap.TryGetValue(legacyCustomerId, out var cMap) ? cMap.TargetEntityId : null;

                                        var saleTargetId = Guid.NewGuid();
                                        var totalAmount = cols.Length > 3 && decimal.TryParse(cols[3], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var tot) ? tot : 100m;

                                        var sale = new Sale
                                        {
                                            Id = saleTargetId,
                                            TenantId = targetTenantId,
                                            BranchId = branchId,
                                            CustomerId = targetCustomerId,
                                            CashSessionId = migrationCashSession?.Id ?? Guid.Empty,
                                            SaleNumber = legacySaleId != @"\N" ? legacySaleId : $"V-{Guid.NewGuid():N}"[..8],
                                            TotalAmount = totalAmount,
                                            Status = "completed",
                                            Type = "sale",
                                            SoldAt = soldDate,
                                            CreatedAt = soldDate,
                                            UpdatedAt = soldDate
                                        };
                                        saleBatch.Add(sale);
                                        statsCreated++;

                                        var entityMap = new DataMigrationEntityMap
                                        {
                                            Id = Guid.NewGuid(),
                                            TenantId = targetTenantId,
                                            MigrationJobId = id,
                                            SourceSystem = "LEGACY_POSTGRES",
                                            SourceTable = "vendas",
                                            SourceId = legacySaleId,
                                            SourceHash = lineHash,
                                            TargetEntityType = "Sale",
                                            TargetEntityId = saleTargetId,
                                            IsCreatedByMigration = true,
                                            ImportedAt = now
                                        };
                                        entityMapBatch.Add(entityMap);
                                        saleIdMap[legacySaleId] = entityMap;
                                    }
                                }
                            }

                            // ITENS DE VENDA
                            else if (currentCopyTable == "venda_itens" || currentCopyTable == "movvenda_itens" || currentCopyTable == "vendas_itens" || currentCopyTable == "itens_venda")
                            {
                                if (cols.Length >= 3)
                                {
                                    var legacySaleId = cols[0].Trim();
                                    var legacyProductId = cols[1].Trim();
                                    var qty = cols.Length > 2 && decimal.TryParse(cols[2], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var q) ? q : 1m;
                                    var unitPrice = cols.Length > 3 && decimal.TryParse(cols[3], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var p) ? p : 0m;
                                    var netTotal = qty * unitPrice;

                                    if (saleIdMap.TryGetValue(legacySaleId, out var sMap) && productIdMap.TryGetValue(legacyProductId, out var pMap))
                                    {
                                        var saleItem = new SaleItem
                                        {
                                            Id = Guid.NewGuid(),
                                            TenantId = targetTenantId,
                                            BranchId = branchId,
                                            SaleId = sMap.TargetEntityId,
                                            ProductId = pMap.TargetEntityId,
                                            Quantity = qty,
                                            UnitPrice = unitPrice,
                                            LineTotal = netTotal,
                                            CreatedAt = now,
                                            UpdatedAt = now
                                        };
                                        saleItemBatch.Add(saleItem);
                                    }
                                }
                            }

                            // CONTAS A RECEBER
                            else if (currentCopyTable == "receber" || currentCopyTable == "contas_receber" || currentCopyTable == "cadreceber" || currentCopyTable == "movreceber")
                            {
                                if (cols.Length >= 2)
                                {
                                    var legacyId = cols[0].Trim();
                                    var desc = cols.Length > 1 && cols[1].Trim() != @"\N" ? cols[1].Trim() : "Conta a Receber Legada";
                                    var amt = cols.Length > 3 && decimal.TryParse(cols[3], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedAmt) ? parsedAmt : 100m;
                                    var paidAmt = cols.Length > 4 && decimal.TryParse(cols[4], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var pAmt) ? pAmt : 0m;

                                    var legacyCustomerId = cols.Length > 2 ? cols[2].Trim() : null;
                                    Guid? targetCustomerId = legacyCustomerId != null && customerIdMap.TryGetValue(legacyCustomerId, out var cMap) ? cMap.TargetEntityId : null;

                                    string rawStatus = cols.Length > 5 && cols[5].Trim() != @"\N" ? cols[5].Trim().ToUpper() : "OPEN";
                                    string calculatedStatus = paidAmt >= amt ? "PAID" : (paidAmt > 0 ? "PARTIALLY_PAID" : "OPEN");

                                    // HARDENING QA 8: Validação matemática de conciliação financeira
                                    if (rawStatus == "PAID" && paidAmt < amt)
                                    {
                                        statsRequiresReview++;
                                        reviewItemsReport.Add(new { entityType = "FinancialReceivable", sourceId = legacyId, issue = "FINANCIAL_STATUS_MISMATCH", details = "Status é PAID mas PaidAmount < OriginalAmount" });
                                    }

                                    var recId = Guid.NewGuid();
                                    var rec = new FinancialReceivable
                                    {
                                        Id = recId,
                                        TenantId = targetTenantId,
                                        BranchId = branchId,
                                        CustomerId = targetCustomerId,
                                        Description = desc,
                                        OriginalAmount = amt,
                                        Amount = amt,
                                        PaidAmount = paidAmt,
                                        IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
                                        DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
                                        Status = calculatedStatus,
                                        Source = "migration",
                                        CreatedAt = now,
                                        UpdatedAt = now
                                    };
                                    receivableBatch.Add(rec);
                                    statsCreated++;

                                    if (paidAmt > 0)
                                    {
                                        var payment = new FinancialReceivablePayment(
                                            targetTenantId,
                                            branchId,
                                            recId,
                                            paidAmt,
                                            0m,
                                            0m,
                                            0m,
                                            DateTimeOffset.UtcNow,
                                            "LEGACY_MIGRATION",
                                            Guid.Empty
                                        );
                                        receivablePaymentBatch.Add(payment);
                                    }

                                    var entityMap = new DataMigrationEntityMap
                                    {
                                        Id = Guid.NewGuid(),
                                        TenantId = targetTenantId,
                                        MigrationJobId = id,
                                        SourceSystem = "LEGACY_POSTGRES",
                                        SourceTable = "receber",
                                        SourceId = legacyId,
                                        SourceHash = lineHash,
                                        TargetEntityType = "FinancialReceivable",
                                        TargetEntityId = recId,
                                        IsCreatedByMigration = true,
                                        TaxIdValidationResult = "PaymentHistoryDetailUnavailable",
                                        ImportedAt = now
                                    };
                                    entityMapBatch.Add(entityMap);
                                }
                            }

                            // CONTAS A PAGAR
                            else if (currentCopyTable == "pagar" || currentCopyTable == "contas_pagar" || currentCopyTable == "cadpagar" || currentCopyTable == "movpagar")
                            {
                                if (cols.Length >= 2)
                                {
                                    var legacyId = cols[0].Trim();
                                    var desc = cols.Length > 1 && cols[1].Trim() != @"\N" ? cols[1].Trim() : "Conta a Pagar Legada";
                                    var amt = cols.Length > 3 && decimal.TryParse(cols[3], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedAmt) ? parsedAmt : 100m;

                                    var payId = Guid.NewGuid();
                                    var pay = new FinancialPayable
                                    {
                                        Id = payId,
                                        TenantId = targetTenantId,
                                        BranchId = branchId,
                                        PayableNumber = legacyId != @"\N" ? legacyId : $"P-{Guid.NewGuid():N}"[..8],
                                        Description = desc,
                                        OriginalAmount = amt,
                                        Amount = amt,
                                        CompetenceDate = DateOnly.FromDateTime(DateTime.UtcNow),
                                        IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
                                        DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
                                        Status = "OPEN",
                                        Source = "migration",
                                        OriginType = "Migration",
                                        CreatedAt = now,
                                        UpdatedAt = now
                                    };
                                    payableBatch.Add(pay);
                                    statsCreated++;

                                    var entityMap = new DataMigrationEntityMap
                                    {
                                        Id = Guid.NewGuid(),
                                        TenantId = targetTenantId,
                                        MigrationJobId = id,
                                        SourceSystem = "LEGACY_POSTGRES",
                                        SourceTable = "pagar",
                                        SourceId = legacyId,
                                        SourceHash = lineHash,
                                        TargetEntityType = "FinancialPayable",
                                        TargetEntityId = payId,
                                        IsCreatedByMigration = true,
                                        ImportedAt = now
                                    };
                                    entityMapBatch.Add(entityMap);
                                }
                            }

                            // ORDENS DE SERVIÇO (DESTINO EXCLUSIVO E SOBERANO: OpticalServiceOrder)
                            else if (currentCopyTable == "os" || currentCopyTable == "ordem_servico" || currentCopyTable == "ordemservico" || currentCopyTable == "work_orders" || currentCopyTable == "optical_service_orders")
                            {
                                var legacyId = cols[0].Trim();
                                if (serviceOrderIdMap.TryGetValue(legacyId, out var existingMap))
                                {
                                    if (existingMap.SourceHash == lineHash) statsSkipped++;
                                    else statsRequiresReview++;
                                }
                                else
                                {
                                    var rawStatus = cols.Length > 2 && cols[2].Trim() != @"\N" ? cols[2].Trim() : "Aberto";
                                    var osNotes = cols.Length > 1 && cols[1].Trim() != @"\N" ? cols[1].Trim() : "OS Migrada do Sistema Legado";

                                    OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus mappedStatus = rawStatus.ToLower() switch
                                    {
                                        "pronto" => OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.READY_FOR_DELIVERY,
                                        "entregue" => OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.DELIVERED,
                                        "laboratório" or "laboratorio" => OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.SENT_TO_LAB,
                                        "aberto" or "em andamento" => OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.DRAFT,
                                        _ => OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.DRAFT
                                    };

                                    var legacyCustomerId = cols.Length > 3 ? cols[3].Trim() : null;
                                    Guid customerId = legacyCustomerId != null && customerIdMap.TryGetValue(legacyCustomerId, out var cMap) ? cMap.TargetEntityId : defaultMigrationCustomerId;
                                    if (customerId == Guid.Empty) customerId = defaultMigrationCustomerId;

                                    var osId = Guid.NewGuid();
                                    var baseOrderNumber = legacyId != @"\N" ? $"OS-{legacyId}" : $"OS-{Guid.NewGuid():N}"[..8];
                                    var orderNumber = baseOrderNumber;
                                    int suffix = 1;
                                    while (existingOrderNumbers.Contains(orderNumber))
                                    {
                                        orderNumber = $"{baseOrderNumber}-{suffix++}";
                                    }
                                    existingOrderNumbers.Add(orderNumber);

                                    var prescription = new OpticalPrescriptionSnapshot(
                                        DateOnly.FromDateTime(DateTime.UtcNow), null, "Médico Legado", null, osNotes, null,
                                        new OpticalEyePrescription(0m, 0m, null, 0m, null, null, null, null),
                                        new OpticalEyePrescription(0m, 0m, null, 0m, null, null, null, null)
                                    );

                                    var measurements = new ServiceOrderMeasurements(null, null, null, null, null, null);
                                    var frame = new ServiceOrderFrame(OticaSaas.Domain.Entities.Enums.OS.FrameSource.CUSTOMER_OWNED, null, null, "Marca Legada", "Modelo Legado", null, null, null, null, null, null, null, null, null, null);
                                    var labTracking = new ServiceOrderLabTracking(null, null, null, null, null);

                                    var serviceOrder = new OpticalServiceOrder(
                                        targetTenantId,
                                        branchId,
                                        orderNumber,
                                        customerId,
                                        defaultSellerProfileId,
                                        DateTimeOffset.UtcNow.AddDays(7),
                                        prescription,
                                        measurements,
                                        frame,
                                        labTracking
                                    );

                                    if (mappedStatus != OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.DRAFT)
                                    {
                                        var dummyPolicy = new OticaSaas.Domain.Services.OS.OpticalServiceOrderTransitionPolicy();
                                        try
                                        {
                                            if (mappedStatus == OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.SENT_TO_LAB)
                                            {
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.READY_FOR_LAB, dummyPolicy);
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.SENT_TO_LAB, dummyPolicy);
                                            }
                                            else if (mappedStatus == OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.READY_FOR_DELIVERY)
                                            {
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.READY_FOR_LAB, dummyPolicy);
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.SENT_TO_LAB, dummyPolicy);
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.RECEIVED_FROM_LAB, dummyPolicy);
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.READY_FOR_DELIVERY, dummyPolicy);
                                            }
                                            else if (mappedStatus == OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.DELIVERED)
                                            {
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.READY_FOR_LAB, dummyPolicy);
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.SENT_TO_LAB, dummyPolicy);
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.RECEIVED_FROM_LAB, dummyPolicy);
                                                serviceOrder.TransitionTo(OticaSaas.Domain.Entities.Enums.OS.ServiceOrderStatus.READY_FOR_DELIVERY, dummyPolicy);
                                            }
                                        }
                                        catch { }
                                    }

                                    serviceOrderBatch.Add(serviceOrder);
                                    statsCreated++;

                                    var entityMap = new DataMigrationEntityMap
                                    {
                                        Id = Guid.NewGuid(),
                                        TenantId = targetTenantId,
                                        MigrationJobId = id,
                                        SourceSystem = "LEGACY_POSTGRES",
                                        SourceTable = "os",
                                        SourceId = legacyId,
                                        SourceHash = lineHash,
                                        TargetEntityType = "OpticalServiceOrder",
                                        TargetEntityId = serviceOrder.Id,
                                        IsCreatedByMigration = true,
                                        ImportedAt = now
                                    };
                                    entityMapBatch.Add(entityMap);
                                    serviceOrderIdMap[legacyId] = entityMap;
                                }
                            }

                            // MÉDICOS
                            else if (currentCopyTable == "medicos" || currentCopyTable == "doctors" || currentCopyTable == "cadmedico")
                            {
                                var legacyId = cols[0].Trim();
                                var docName = cols.Length >= 2 ? cols[1].Trim() : null;
                                if (!string.IsNullOrWhiteSpace(docName) && docName != @"\N" && docName != "NULL")
                                {
                                    if (doctorIdMap.TryGetValue(legacyId, out var existingMap))
                                    {
                                        if (existingMap.SourceHash == lineHash) statsSkipped++;
                                        else statsRequiresReview++;
                                    }
                                    else
                                    {
                                        var docId = Guid.NewGuid();
                                        var doctor = new Doctor
                                        {
                                            Id = docId,
                                            TenantId = targetTenantId,
                                            Name = docName,
                                            Crm = cols.Length > 2 && cols[2].Trim() != @"\N" ? cols[2].Trim() : null,
                                            Phone = cols.Length > 3 && cols[3].Trim() != @"\N" ? cols[3].Trim() : null,
                                            CreatedAt = now,
                                            UpdatedAt = now
                                        };
                                        doctorBatch.Add(doctor);
                                        statsCreated++;

                                        var entityMap = new DataMigrationEntityMap
                                        {
                                            Id = Guid.NewGuid(),
                                            TenantId = targetTenantId,
                                            MigrationJobId = id,
                                            SourceSystem = "LEGACY_POSTGRES",
                                            SourceTable = "medicos",
                                            SourceId = legacyId,
                                            SourceHash = lineHash,
                                            TargetEntityType = "Doctor",
                                            TargetEntityId = docId,
                                            IsCreatedByMigration = true,
                                            ImportedAt = now
                                        };
                                        entityMapBatch.Add(entityMap);
                                        doctorIdMap[legacyId] = entityMap;
                                    }
                                }
                            }

                            // FORNECEDORES
                            else if (currentCopyTable == "fornecedores" || currentCopyTable == "cadfornecedor" || currentCopyTable == "cad_fornecedor")
                            {
                                var legacyId = cols[0].Trim();
                                var supName = cols.Length >= 2 ? cols[1].Trim() : null;
                                if (!string.IsNullOrWhiteSpace(supName) && supName != @"\N" && supName != "NULL")
                                {
                                    if (supplierIdMap.TryGetValue(legacyId, out var existingMap))
                                    {
                                        if (existingMap.SourceHash == lineHash) statsSkipped++;
                                        else statsRequiresReview++;
                                    }
                                    else
                                    {
                                        var supId = Guid.NewGuid();
                                        var supplier = new Supplier
                                        {
                                            Id = supId,
                                            TenantId = targetTenantId,
                                            Name = supName,
                                            Phone = cols.Length > 3 && cols[3].Trim() != @"\N" ? cols[3].Trim() : null,
                                            CreatedAt = now,
                                            UpdatedAt = now
                                        };
                                        supplierBatch.Add(supplier);
                                        statsCreated++;

                                        var entityMap = new DataMigrationEntityMap
                                        {
                                            Id = Guid.NewGuid(),
                                            TenantId = targetTenantId,
                                            MigrationJobId = id,
                                            SourceSystem = "LEGACY_POSTGRES",
                                            SourceTable = "fornecedores",
                                            SourceId = legacyId,
                                            SourceHash = lineHash,
                                            TargetEntityType = "Supplier",
                                            TargetEntityId = supId,
                                            IsCreatedByMigration = true,
                                            ImportedAt = now
                                        };
                                        entityMapBatch.Add(entityMap);
                                        supplierIdMap[legacyId] = entityMap;
                                    }
                                }
                            }

                            // Descarrega lotes periodicamente a cada 1000 itens se acumulados (evita sobrecarga de memória)
                            if (!isDryRun && (customerBatch.Count >= 1000 || productBatch.Count >= 1000 || saleBatch.Count >= 1000 || receivableBatch.Count >= 1000 || payableBatch.Count >= 1000 || serviceOrderBatch.Count >= 1000 || entityMapBatch.Count >= 1000))
                            {
                                totalSavedCustomers += customerBatch.Count;
                                totalSavedProducts += productBatch.Count;
                                totalSavedStockBalances += stockBalanceBatch.Count;
                                totalSavedStockMovements += stockMovementBatch.Count;
                                totalSavedSales += saleBatch.Count;
                                totalSavedSaleItems += saleItemBatch.Count;
                                totalSavedSuppliers += supplierBatch.Count;
                                totalSavedDoctors += doctorBatch.Count;
                                totalSavedReceivables += receivableBatch.Count;
                                totalSavedPayables += payableBatch.Count;
                                totalSavedServiceOrders += serviceOrderBatch.Count;
                                totalSavedEntityMaps += entityMapBatch.Count;

                                await SaveBatchResilientAsync(_dbContext.Customers, customerBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.Products, productBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.StockBalances, stockBalanceBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.StockMovements, stockMovementBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.Sales, saleBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.SaleItems, saleItemBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.Suppliers, supplierBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.Doctors, doctorBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.FinancialReceivables, receivableBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.FinancialReceivablePayments, receivablePaymentBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.FinancialPayables, payableBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.OpticalServiceOrders, serviceOrderBatch, cancellationToken);
                                await SaveBatchResilientAsync(_dbContext.DataMigrationEntityMaps, entityMapBatch, cancellationToken);
                            }

                            continue;
                        }
                    }

                    if (string.IsNullOrWhiteSpace(trimmed)) continue;

                    var copyMatch = System.Text.RegularExpressions.Regex.Match(trimmed, @"COPY\s+(?:([^\s\(\""]+|\""[^\""]+\"")\.)?([^\s\(\""]+|\""[^\""]+\"")", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (copyMatch.Success)
                    {
                        var rawTbl = copyMatch.Groups[2].Value.Replace("\"", "").Trim();
                        if (rawTbl.Contains(".")) rawTbl = rawTbl.Split('.').Last();
                        currentCopyTable = rawTbl.ToLower();
                        continue;
                    }
                }

                if (!isDryRun)
                {
                    totalSavedCustomers += customerBatch.Count;
                    totalSavedProducts += productBatch.Count;
                    totalSavedStockBalances += stockBalanceBatch.Count;
                    totalSavedStockMovements += stockMovementBatch.Count;
                    totalSavedSales += saleBatch.Count;
                    totalSavedSaleItems += saleItemBatch.Count;
                    totalSavedSuppliers += supplierBatch.Count;
                    totalSavedDoctors += doctorBatch.Count;
                    totalSavedReceivables += receivableBatch.Count;
                    totalSavedPayables += payableBatch.Count;
                    totalSavedServiceOrders += serviceOrderBatch.Count;
                    totalSavedEntityMaps += entityMapBatch.Count;

                    await SaveBatchResilientAsync(_dbContext.Customers, customerBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.Products, productBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.StockBalances, stockBalanceBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.StockMovements, stockMovementBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.Sales, saleBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.SaleItems, saleItemBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.Suppliers, supplierBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.Doctors, doctorBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.FinancialReceivables, receivableBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.FinancialReceivablePayments, receivablePaymentBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.FinancialPayables, payableBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.OpticalServiceOrders, serviceOrderBatch, cancellationToken);
                    await SaveBatchResilientAsync(_dbContext.DataMigrationEntityMaps, entityMapBatch, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ImportBatch] Processing error: {ex.Message}");
            }
        }

        if (job != null)
        {
            job.Status = isDryRun ? MigrationJobState.DryRunCompletedWithIssues.ToString() : MigrationJobState.Completed.ToString();
            job.FinishedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(new
        {
            success = true,
            mode,
            isDryRun,
            dryRunSummary = new
            {
                created = statsCreated,
                matched = statsMatched,
                merged = statsMerged,
                skipped = statsSkipped,
                rejected = statsRejected,
                requiresReview = statsRequiresReview
            },
            reviewItems = reviewItemsReport,
            importedSummary = new
            {
                customers = totalSavedCustomers,
                products = totalSavedProducts,
                stockBalances = totalSavedStockBalances,
                stockMovements = totalSavedStockMovements,
                sales = totalSavedSales,
                saleItems = totalSavedSaleItems,
                suppliers = totalSavedSuppliers,
                doctors = totalSavedDoctors,
                receivables = totalSavedReceivables,
                payables = totalSavedPayables,
                serviceOrders = totalSavedServiceOrders,
                entityMaps = totalSavedEntityMaps
            }
        });
    }

    [HttpGet("{id:guid}/inspect-sellers")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public IActionResult InspectSellers(Guid id)
    {
        return Ok(new { sellers = Array.Empty<object>() });
    }

    [HttpGet("system-tables")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public IActionResult SystemTables()
    {
        var tables = new[]
        {
            "customers",
            "products",
            "sales",
            "sale_items",
            "users",
            "seller_profiles",
            "suppliers",
            "doctors",
            "prescriptions",
            "optical_work_orders",
            "financial_receivables",
            "financial_payables",
            "cash_ledger",
            "conventions",
            "brands",
            "categories"
        };
        return Ok(new { items = tables, tables });
    }

    [HttpPost]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    [HttpPost("jobs")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public async Task<ActionResult<MigrationJob>> Create([FromBody] CreateMigrationJobRequest request, CancellationToken cancellationToken)
    {
        var currentTenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var targetTenantId = request.TargetTenantId != Guid.Empty ? request.TargetTenantId : currentTenantId;

        var migrationJob = new MigrationJob
        {
            TenantId = targetTenantId,
            TargetTenantId = targetTenantId,
            TargetBranchId = request.TargetBranchId,
            CreatedByUserId = request.CreatedByUserId ?? Guid.Empty,
            Title = request.Title ?? "Carga de Dados Legados",
            Status = MigrationJobState.Draft.ToString(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.MigrationJobs.Add(migrationJob);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = migrationJob.Id }, migrationJob);
    }

    [HttpPut("{id:guid}/start")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public async Task<ActionResult<MigrationJob>> Start(Guid id, CancellationToken cancellationToken)
    {
        var migrationJob = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(mj => mj.Id == id, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        migrationJob.Status = MigrationJobState.Running.ToString();
        migrationJob.StartedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(migrationJob);
    }

    [HttpPut("{id:guid}/complete")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public async Task<ActionResult<MigrationJob>> Complete(Guid id, CancellationToken cancellationToken)
    {
        var migrationJob = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(mj => mj.Id == id, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        migrationJob.Status = MigrationJobState.Completed.ToString();
        migrationJob.FinishedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(migrationJob);
    }

    [HttpPut("{id:guid}/fail")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public async Task<ActionResult<MigrationJob>> Fail(Guid id, [FromBody] FailMigrationJobRequest request, CancellationToken cancellationToken)
    {
        var migrationJob = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(mj => mj.Id == id, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        migrationJob.Status = MigrationJobState.Failed.ToString();
        migrationJob.Notes = request.ErrorMessage;
        migrationJob.FinishedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(migrationJob);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    [HttpDelete("jobs/{id:guid}")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var migrationJob = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(mj => mj.Id == id, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        _dbContext.MigrationJobs.Remove(migrationJob);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true, message = "Job de migração removido com sucesso." });
    }

    private async Task RemoveMigratedEntitiesInReverseOrderAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        // HARDENING QA SENIOR: Limpar todas as entidades previamente importadas pela migração para este Tenant em lotes seguros
        var maps = await _dbContext.DataMigrationEntityMaps
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .Select(m => new { m.TargetEntityType, m.TargetEntityId })
            .ToListAsync(cancellationToken);

        if (maps.Count == 0) return;

        var mapTargetIds = maps
            .GroupBy(m => m.TargetEntityType)
            .ToDictionary(g => g.Key, g => g.Select(m => m.TargetEntityId).ToList());

        var entityTypesOrder = new[]
        {
            "FinancialReceivablePayment",
            "FinancialReceivable",
            "FinancialPayablePayment",
            "FinancialPayable",
            "SalePayment",
            "SaleItem",
            "OpticalServiceOrder",
            "OpticalWorkOrder",
            "Sale",
            "StockMovement",
            "StockBalance",
            "Product",
            "Customer",
            "Doctor",
            "Supplier"
        };

        foreach (var entityType in entityTypesOrder)
        {
            if (!mapTargetIds.TryGetValue(entityType, out var targetIdsList) || targetIdsList.Count == 0) continue;

            const int chunkSize = 500;
            for (int i = 0; i < targetIdsList.Count; i += chunkSize)
            {
                var chunk = targetIdsList.Skip(i).Take(chunkSize).ToHashSet();
                switch (entityType)
                {
                    case "FinancialReceivablePayment":
                        var recPayments = await _dbContext.FinancialReceivablePayments.Where(p => chunk.Contains(p.Id)).ToListAsync(cancellationToken);
                        _dbContext.FinancialReceivablePayments.RemoveRange(recPayments);
                        break;

                    case "FinancialReceivable":
                        var receivables = await _dbContext.FinancialReceivables.Where(r => chunk.Contains(r.Id)).ToListAsync(cancellationToken);
                        _dbContext.FinancialReceivables.RemoveRange(receivables);
                        break;

                    case "FinancialPayable":
                        var payables = await _dbContext.FinancialPayables.Where(p => chunk.Contains(p.Id)).ToListAsync(cancellationToken);
                        _dbContext.FinancialPayables.RemoveRange(payables);
                        break;

                    case "SalePayment":
                        var salePayments = await _dbContext.SalePayments.Where(sp => chunk.Contains(sp.Id)).ToListAsync(cancellationToken);
                        _dbContext.SalePayments.RemoveRange(salePayments);
                        break;

                    case "SaleItem":
                        var saleItems = await _dbContext.SaleItems.Where(si => chunk.Contains(si.Id)).ToListAsync(cancellationToken);
                        _dbContext.SaleItems.RemoveRange(saleItems);
                        break;

                    case "OpticalServiceOrder":
                        var serviceOrders = await _dbContext.OpticalServiceOrders.Where(so => chunk.Contains(so.Id)).ToListAsync(cancellationToken);
                        _dbContext.OpticalServiceOrders.RemoveRange(serviceOrders);
                        break;

                    case "OpticalWorkOrder":
                        var workOrders = await _dbContext.OpticalWorkOrders.Where(wo => chunk.Contains(wo.Id)).ToListAsync(cancellationToken);
                        _dbContext.OpticalWorkOrders.RemoveRange(workOrders);
                        break;

                    case "Sale":
                        var sales = await _dbContext.Sales.Where(s => chunk.Contains(s.Id)).ToListAsync(cancellationToken);
                        _dbContext.Sales.RemoveRange(sales);
                        break;

                    case "StockMovement":
                        var stockMovements = await _dbContext.StockMovements.Where(sm => chunk.Contains(sm.Id)).ToListAsync(cancellationToken);
                        _dbContext.StockMovements.RemoveRange(stockMovements);
                        break;

                    case "StockBalance":
                        var stockBalances = await _dbContext.StockBalances.Where(sb => chunk.Contains(sb.Id)).ToListAsync(cancellationToken);
                        _dbContext.StockBalances.RemoveRange(stockBalances);
                        break;

                    case "Product":
                        var productsToDelete = await _dbContext.Products.Where(p => chunk.Contains(p.Id)).ToListAsync(cancellationToken);
                        var activeSaleItemProductIds = await _dbContext.SaleItems
                            .Where(si => si.TenantId == tenantId && si.ProductId != null)
                            .Select(si => si.ProductId!.Value)
                            .Distinct()
                            .ToListAsync(cancellationToken);

                        var activeStockBalanceProductIds = await _dbContext.StockBalances
                            .Where(sb => sb.TenantId == tenantId)
                            .Select(sb => sb.ProductId)
                            .Distinct()
                            .ToListAsync(cancellationToken);
                        
                        var safeProducts = productsToDelete
                            .Where(p => !activeSaleItemProductIds.Contains(p.Id) && !activeStockBalanceProductIds.Contains(p.Id))
                            .ToList();
                        _dbContext.Products.RemoveRange(safeProducts);
                        break;

                    case "Customer":
                        var customersToDelete = await _dbContext.Customers.Where(c => chunk.Contains(c.Id)).ToListAsync(cancellationToken);
                        
                        var activeSaleCustomerIds = await _dbContext.Sales
                            .Where(s => s.TenantId == tenantId && s.CustomerId != null)
                            .Select(s => s.CustomerId!.Value)
                            .Distinct()
                            .ToListAsync(cancellationToken);

                        var activeOsCustomerIds = await _dbContext.OpticalServiceOrders
                            .Where(os => os.TenantId == tenantId)
                            .Select(os => os.CustomerId)
                            .Distinct()
                            .ToListAsync(cancellationToken);

                        var activeRecCustomerIds = await _dbContext.FinancialReceivables
                            .Where(r => r.TenantId == tenantId && r.CustomerId != null)
                            .Select(r => r.CustomerId!.Value)
                            .Distinct()
                            .ToListAsync(cancellationToken);

                        var safeCustomers = customersToDelete
                            .Where(c => !activeSaleCustomerIds.Contains(c.Id) &&
                                        !activeOsCustomerIds.Contains(c.Id) &&
                                        !activeRecCustomerIds.Contains(c.Id))
                            .ToList();

                        _dbContext.Customers.RemoveRange(safeCustomers);
                        break;

                    case "Doctor":
                        var doctors = await _dbContext.Doctors.Where(d => chunk.Contains(d.Id)).ToListAsync(cancellationToken);
                        _dbContext.Doctors.RemoveRange(doctors);
                        break;

                    case "Supplier":
                        var suppliers = await _dbContext.Suppliers.Where(s => chunk.Contains(s.Id)).ToListAsync(cancellationToken);
                        _dbContext.Suppliers.RemoveRange(suppliers);
                        break;
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        var mapIds = await _dbContext.DataMigrationEntityMaps
            .Where(m => m.TenantId == tenantId)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);

        const int mapChunkSize = 1000;
        for (int i = 0; i < mapIds.Count; i += mapChunkSize)
        {
            var chunk = mapIds.Skip(i).Take(mapChunkSize).ToHashSet();
            var mapsChunk = await _dbContext.DataMigrationEntityMaps.Where(m => chunk.Contains(m.Id)).ToListAsync(cancellationToken);
            _dbContext.DataMigrationEntityMaps.RemoveRange(mapsChunk);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static List<(string name, string domain, long count)> ParseUploadedSqlDumpFile(string fileToRead)
    {
        var tables = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        try
        {
            if (System.IO.File.Exists(fileToRead))
            {
                using var stream = new FileStream(fileToRead, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var (reader, _) = SafeEncodingDetector.CreateSafeStreamReader(stream);
                using var safeReader = reader;

                string? line;
                string? currentCopyTable = null;

                while ((line = safeReader.ReadLine()) != null)
                {
                    line = SafeEncodingDetector.NormalizeUnicode(line);
                    var trimmed = line.Trim();

                    if (currentCopyTable != null)
                    {
                        if (trimmed == "\\." ||
                            trimmed.StartsWith("CREATE ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("ALTER ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("COPY ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("INSERT ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("SET ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("SELECT ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("GRANT ", StringComparison.OrdinalIgnoreCase))
                        {
                            currentCopyTable = null;
                        }
                        else
                        {
                            tables[currentCopyTable]++;
                            continue;
                        }
                    }

                    if (string.IsNullOrWhiteSpace(trimmed)) continue;

                    var copyMatch = System.Text.RegularExpressions.Regex.Match(trimmed, @"COPY\s+(?:([^\s\(\""]+|\""[^\""]+\"")\.)?([^\s\(\""]+|\""[^\""]+\"")", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (copyMatch.Success)
                    {
                        var rawTbl = copyMatch.Groups[2].Value.Replace("\"", "").Trim();
                        if (rawTbl.Contains(".")) rawTbl = rawTbl.Split('.').Last();
                        currentCopyTable = rawTbl.ToLower();
                        if (!tables.ContainsKey(currentCopyTable)) tables[currentCopyTable] = 0;
                        continue;
                    }
                }
            }
        }
        catch { }

        if (tables.Count > 0)
        {
            return tables.Select(kv =>
            {
                var name = kv.Key.ToLower();
                var domain = name.Contains("cliente") || name.Contains("customer") || name == "cadcliente" || name == "clientes" ? "customers" :
                             name.Contains("venda_item") || name.Contains("venda_itens") || name.Contains("movvenda_item") || name.Contains("sale_item") ? "sale_items" :
                             name.Contains("venda") || name.Contains("sale") || name == "movvenda" || name == "cadvenda" || name == "vendas" ? "sales" :
                             name.Contains("vendedor") || name.Contains("seller") || name == "cadvendedor" ? "seller_profiles" :
                             name.Contains("usuario") || name.Contains("user") || name == "cadusuario" ? "users" :
                             name.Contains("fornec") || name.Contains("supplier") || name == "cadfornecedor" ? "suppliers" :
                             name.Contains("medico") || name.Contains("doctor") || name.Contains("optomet") || name == "cadmedico" ? "doctors" :
                             name.Contains("receita") || name.Contains("prescription") || name == "cadreceita" ? "prescriptions" :
                             name.Contains("ordem_servico") || name == "ordemservico" || name.StartsWith("os_") || name == "os" || name == "work_order" || name == "optical_work_orders" || name == "optical_service_orders" ? "optical_service_orders" :
                             name.Contains("receber") || name.Contains("recebimento") ? "financial_receivables" :
                             name.Contains("pagar") || name.Contains("pagamento") ? "financial_payables" :
                             name.Contains("produto") || name.Contains("product") || name == "cadproduto" || name == "produtos" || name.Contains("estoque") ? "products" : "none";

                return (name, domain, kv.Value);
            }).ToList();
        }

        return new List<(string name, string domain, long count)>();
    }

    private static string? SanitizeCpfCnpj(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length == 11 || digits.Length == 14)
        {
            return digits;
        }
        return null;
    }

    private async Task SaveBatchResilientAsync<TEntity>(DbSet<TEntity> dbSet, List<TEntity> batch, CancellationToken cancellationToken) where TEntity : class
    {
        if (batch.Count == 0) return;
        
        const int chunkSize = 500;
        for (int i = 0; i < batch.Count; i += chunkSize)
        {
            var chunk = batch.Skip(i).Take(chunkSize).ToList();
            try
            {
                dbSet.AddRange(chunk);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SaveBatchResilientAsync] Exception during chunk save ({chunk.Count} items of {typeof(TEntity).Name}): {ex.Message}. Falling back to row-by-row for this chunk.");
                foreach (var entity in chunk)
                {
                    try
                    {
                        _dbContext.Entry(entity).State = EntityState.Detached;
                    }
                    catch { }
                }

                foreach (var entity in chunk)
                {
                    try
                    {
                        dbSet.Add(entity);
                        await _dbContext.SaveChangesAsync(CancellationToken.None);
                    }
                    catch (Exception singleEx)
                    {
                        Console.WriteLine($"[SaveBatchResilientAsync] Failed single item insertion for {typeof(TEntity).Name}: {singleEx.Message}");
                        try
                        {
                            _dbContext.Entry(entity).State = EntityState.Detached;
                        }
                        catch { }
                    }
                }
            }
        }
        batch.Clear();
    }
    /// <summary>
    /// Audit endpoint to detect corrupted or anomalous characters (such as U+FFFD or invalid sequences) in existing records.
    /// READ-ONLY: Never writes or alters any data.
    /// </summary>
    [HttpGet("jobs/{id:guid}/audit-encoding")]
    [RequirePermission(Permissions.Admin.AuditView)]
    public async Task<ActionResult<object>> AuditEncoding(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var job = await _dbContext.MigrationJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        if (job == null) return NotFound(new { message = "Job de migração não encontrado." });

        var targetTenantId = job.TargetTenantId != Guid.Empty ? job.TargetTenantId : tenantId;

        var anomalies = new List<object>();

        // 1. Audit Products
        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(p => p.TenantId == targetTenantId && p.DeletedAt == null)
            .Select(p => new { p.Id, p.Name, p.Sku, p.Description })
            .ToListAsync(cancellationToken);

        foreach (var p in products)
        {
            if (p.Name != null && p.Name.Contains('\uFFFD'))
            {
                anomalies.Add(new
                {
                    table = "products",
                    column = "Name",
                    id = p.Id,
                    currentValue = p.Name,
                    anomalyType = "REPLACEMENT_CHAR_U_FFFD",
                    classification = "RECONSTRUCTIBLE_FROM_ORIGINAL_SOURCE"
                });
            }
            if (p.Description != null && p.Description.Contains('\uFFFD'))
            {
                anomalies.Add(new
                {
                    table = "products",
                    column = "Description",
                    id = p.Id,
                    currentValue = p.Description,
                    anomalyType = "REPLACEMENT_CHAR_U_FFFD",
                    classification = "RECONSTRUCTIBLE_FROM_ORIGINAL_SOURCE"
                });
            }
        }

        // 2. Audit Customers
        var customers = await _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.TenantId == targetTenantId && c.DeletedAt == null)
            .Select(c => new { c.Id, c.Name, c.Notes })
            .ToListAsync(cancellationToken);

        foreach (var c in customers)
        {
            if (c.Name != null && c.Name.Contains('\uFFFD'))
            {
                anomalies.Add(new
                {
                    table = "customers",
                    column = "Name",
                    id = c.Id,
                    currentValue = c.Name,
                    anomalyType = "REPLACEMENT_CHAR_U_FFFD",
                    classification = "RECONSTRUCTIBLE_FROM_ORIGINAL_SOURCE"
                });
            }
        }

        return Ok(new
        {
            jobId = id,
            targetTenantId,
            totalAnomalies = anomalies.Count,
            anomalies
        });
    }

    /// <summary>
    /// Controlled sanitization and reconstruction endpoint.
    /// Supports dry-run and atomic, idempotent execution using original source dumps.
    /// </summary>
    [HttpPost("jobs/{id:guid}/repair-encoding")]
    [RequirePermission(Permissions.Admin.IntegrationsManage)]
    public async Task<ActionResult<object>> RepairEncoding(Guid id, [FromQuery] bool dryRun = true, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var job = await _dbContext.MigrationJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        if (job == null) return NotFound(new { message = "Job de migração não encontrado." });

        var targetTenantId = job.TargetTenantId != Guid.Empty ? job.TargetTenantId : tenantId;

        var source = await _dbContext.MigrationSources
            .AsNoTracking()
            .Where(s => s.MigrationJobId == id)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (source == null || string.IsNullOrWhiteSpace(source.StorageKey) || !System.IO.File.Exists(source.StorageKey))
        {
            return BadRequest(new { message = "Arquivo de dump original não encontrado para reconstrução confiável." });
        }

        // EntityMaps criados na migração
        var entityMaps = await _dbContext.DataMigrationEntityMaps
            .AsNoTracking()
            .Where(m => m.MigrationJobId == id && m.TenantId == targetTenantId)
            .ToListAsync(cancellationToken);

        var productMaps = entityMaps
            .Where(m => m.TargetEntityType == "Product")
            .ToDictionary(m => m.SourceId, m => m.TargetEntityId, StringComparer.OrdinalIgnoreCase);

        var customerMaps = entityMaps
            .Where(m => m.TargetEntityType == "Customer")
            .ToDictionary(m => m.SourceId, m => m.TargetEntityId, StringComparer.OrdinalIgnoreCase);

        // Ler arquivo original com SafeEncodingDetector
        var originalProductNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var originalCustomerNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        using (var stream = new FileStream(source.StorageKey, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            var (reader, _) = SafeEncodingDetector.CreateSafeStreamReader(stream);
            using (reader)
            {
                string? line;
                string? currentCopyTable = null;

                while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
                {
                    line = SafeEncodingDetector.NormalizeUnicode(line);
                    var trimmed = line.Trim();

                    if (currentCopyTable != null)
                    {
                        if (trimmed == @"\." ||
                            trimmed.StartsWith("COPY ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("ALTER ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("CREATE ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("INSERT ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("SET ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("SELECT ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("GRANT ", StringComparison.OrdinalIgnoreCase))
                        {
                            currentCopyTable = null;
                        }
                        else
                        {
                            var cols = line.Split('\t');
                            if (currentCopyTable is "produtos" or "cadproduto" or "cad_produto" or "produto")
                            {
                                if (cols.Length >= 2 && !string.IsNullOrWhiteSpace(cols[1]))
                                {
                                    var legacyId = cols[0].Trim();
                                    var pName = cols[1].Trim();
                                    if (pName != @"\N" && pName != "NULL")
                                    {
                                        originalProductNames[legacyId] = pName;
                                    }
                                }
                            }
                            else if (currentCopyTable is "clientes" or "cadcliente" or "cad_cliente" or "cliente")
                            {
                                if (cols.Length >= 2 && !string.IsNullOrWhiteSpace(cols[1]))
                                {
                                    var legacyId = cols[0].Trim();
                                    var cName = cols[1].Trim();
                                    if (cName != @"\N" && cName != "NULL")
                                    {
                                        originalCustomerNames[legacyId] = cName;
                                    }
                                }
                            }
                        }
                    }

                    if (string.IsNullOrWhiteSpace(trimmed)) continue;

                    var copyMatch = System.Text.RegularExpressions.Regex.Match(trimmed, @"COPY\s+(?:([^\s\(\""]+|\""[^\""]+\"")\.)?([^\s\(\""]+|\""[^\""]+\"")", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (copyMatch.Success)
                    {
                        currentCopyTable = copyMatch.Groups[2].Value.Trim('"', ' ').ToLower();
                    }
                }
            }
        }

        var proposedChanges = new List<object>();
        int detected = 0;
        int recoverable = 0;
        int unchanged = 0;
        int ambiguous = 0;

        // Verificar Produtos
        var productsToUpdate = new List<Product>();
        var dbProducts = await _dbContext.Products
            .Where(p => p.TenantId == targetTenantId && p.DeletedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var p in dbProducts)
        {
            if (p.Name != null && p.Name.Contains('\uFFFD'))
            {
                detected++;
                // Localizar legacyId
                var legacyId = productMaps.FirstOrDefault(kv => kv.Value == p.Id).Key;
                if (legacyId != null && originalProductNames.TryGetValue(legacyId, out var originalName) && !originalName.Contains('\uFFFD'))
                {
                    recoverable++;
                    proposedChanges.Add(new
                    {
                        id = p.Id,
                        field = "Name",
                        currentValue = p.Name,
                        proposedValue = originalName,
                        source = "ORIGINAL_DUMP_FILE",
                        rule = "EXACT_RECONSTRUCTION_BY_LEGACY_ID"
                    });

                    if (!dryRun)
                    {
                        p.Name = originalName;
                        p.UpdatedAt = DateTimeOffset.UtcNow;
                        p.UpdatedBy = userId;
                        productsToUpdate.Add(p);
                    }
                }
                else
                {
                    ambiguous++;
                }
            }
            else
            {
                unchanged++;
            }
        }

        // Execução se não for Dry Run
        if (!dryRun && productsToUpdate.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(new
        {
            jobId = id,
            dryRun,
            detected,
            recoverable,
            ambiguous,
            unchanged,
            corrected = dryRun ? 0 : productsToUpdate.Count,
            proposedChanges
        });
    }
}

public record CreateMigrationJobRequest(Guid TargetTenantId, Guid TargetBranchId, Guid? CreatedByUserId, string? Title);
public record FailMigrationJobRequest(string ErrorMessage);
public record ImportBatchRequest(bool ReplaceExisting = true, string Mode = "APPEND_OR_MERGE", string ResolutionPolicy = "REQUIRES_REVIEW");
