using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Contracts.Customers;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("customers")]
[Route("api/customers")]
[Route("api/cadastros/clientes")]
public sealed class CustomersController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CustomersController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [RequirePermission(Permissions.Customers.View)]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var searchTerm = q.Trim().ToLower();
            if (searchTerm != "%")
            {
                query = query.Where(c =>
                    c.Name.ToLower().Contains(searchTerm) ||
                    (c.Cpf != null && c.Cpf.Contains(searchTerm)) ||
                    (c.Phone != null && c.Phone.Contains(searchTerm)) ||
                    (c.Email != null && c.Email.ToLower().Contains(searchTerm)));
            }
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CustomerDto
            {
                Id = c.Id,
                TenantId = c.TenantId,
                OriginBranchId = c.OriginBranchId,
                Name = c.Name,
                Cpf = c.Cpf,
                Rg = c.Rg,
                BirthDate = c.BirthDate,
                Gender = c.Gender,
                Email = c.Email,
                Phone = c.Phone,
                Whatsapp = c.Whatsapp,
                Address = c.Address,
                Tags = c.Tags,
                Notes = c.Notes,
                InsuranceId = c.InsuranceId,
                CustomerType = c.CustomerType,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Customers.View)]
    public async Task<ActionResult<CustomerDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return NotFound(new { message = "Cliente não encontrado." });
        }

        var dto = new CustomerDto
        {
            Id = customer.Id,
            TenantId = customer.TenantId,
            OriginBranchId = customer.OriginBranchId,
            Name = customer.Name,
            Cpf = customer.Cpf,
            Rg = customer.Rg,
            BirthDate = customer.BirthDate,
            Gender = customer.Gender,
            Email = customer.Email,
            Phone = customer.Phone,
            Whatsapp = customer.Whatsapp,
            Address = customer.Address,
            Tags = customer.Tags,
            Notes = customer.Notes,
            InsuranceId = customer.InsuranceId,
            CustomerType = customer.CustomerType,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };

        return Ok(dto);
    }

    [HttpPost]
    [RequirePermission(Permissions.Customers.Create)]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Nome do cliente é obrigatório." });
        }

        // Normalizar CPF / CNPJ (apenas dígitos)
        var normalizedCpf = !string.IsNullOrWhiteSpace(request.Cpf)
            ? System.Text.RegularExpressions.Regex.Replace(request.Cpf, @"\D", "")
            : null;

        // Verificar unicidade do CPF/CNPJ dentro do tenant
        if (!string.IsNullOrWhiteSpace(normalizedCpf))
        {
            var cpfExists = await _dbContext.Customers
                .AnyAsync(c => c.TenantId == tenantId && c.Cpf == normalizedCpf && c.DeletedAt == null, cancellationToken);

            if (cpfExists)
            {
                return Conflict(new { message = "CPF/CNPJ já cadastrado neste tenant." });
            }
        }

        // Validar filial de origem se informada (não restringe visualização tenant-wide, apenas registra contexto de origem)
        if (request.OriginBranchId.HasValue)
        {
            var branchExists = await _dbContext.Branches
                .AnyAsync(b => b.TenantId == tenantId && b.Id == request.OriginBranchId.Value && b.DeletedAt == null, cancellationToken);
            if (!branchExists)
            {
                return BadRequest(new { message = "A filial de origem informada é inválida ou não pertence ao tenant." });
            }
        }

        string? jsonAddress = null;
        if (!string.IsNullOrWhiteSpace(request.Address))
        {
            var trimmed = request.Address.Trim();
            if ((trimmed.StartsWith("{") && trimmed.EndsWith("}")) || (trimmed.StartsWith("[") && trimmed.EndsWith("]")) || (trimmed.StartsWith("\"") && trimmed.EndsWith("\"")))
            {
                jsonAddress = trimmed;
            }
            else
            {
                jsonAddress = System.Text.Json.JsonSerializer.Serialize(new { raw = trimmed });
            }
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OriginBranchId = request.OriginBranchId,
            Name = request.Name.Trim(),
            Cpf = normalizedCpf,
            Rg = request.Rg?.Trim(),
            BirthDate = request.BirthDate,
            Gender = request.Gender?.Trim(),
            Email = request.Email?.Trim().ToLowerInvariant(),
            Phone = request.Phone?.Trim(),
            Whatsapp = request.Whatsapp?.Trim(),
            Address = jsonAddress,
            Tags = request.Tags,
            Notes = request.Notes?.Trim(),
            InsuranceId = request.InsuranceId,
            CustomerType = request.CustomerType?.Trim() ?? "individual",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var isRelational = _dbContext.Database.IsRelational();
        await using var transaction = isRelational ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            _dbContext.Customers.Add(customer);

            _dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OccurredAt = DateTimeOffset.UtcNow,
                ActorUserId = actorUserId,
                BranchId = request.OriginBranchId,
                Action = "customer.created",
                EntityType = "Customer",
                EntityId = customer.Id,
                Source = "CustomersController.Create",
                Metadata = System.Text.Json.JsonSerializer.Serialize(new
                {
                    customer.Name,
                    customer.Cpf,
                    customer.OriginBranchId
                })
            });

            await _dbContext.SaveChangesAsync(cancellationToken);

            if (transaction != null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("ux_customers_tenant_cpf") == true || ex.Message.Contains("ux_customers_tenant_cpf"))
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            return Conflict(new { message = "CPF/CNPJ já cadastrado neste tenant." });
        }
        catch
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }

        var dto = new CustomerDto
        {
            Id = customer.Id,
            TenantId = customer.TenantId,
            OriginBranchId = customer.OriginBranchId,
            Name = customer.Name,
            Cpf = customer.Cpf,
            Rg = customer.Rg,
            BirthDate = customer.BirthDate,
            Gender = customer.Gender,
            Email = customer.Email,
            Phone = customer.Phone,
            Whatsapp = customer.Whatsapp,
            Address = customer.Address,
            Tags = customer.Tags,
            Notes = customer.Notes,
            InsuranceId = customer.InsuranceId,
            CustomerType = customer.CustomerType,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };

        return CreatedAtAction(nameof(Get), new { id = customer.Id }, dto);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<ActionResult<CustomerDto>> Update(Guid id, [FromBody] UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return NotFound(new { message = "Cliente não encontrado." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Nome do cliente é obrigatório." });
        }

        // Normalizar CPF / CNPJ
        var normalizedCpf = !string.IsNullOrWhiteSpace(request.Cpf)
            ? System.Text.RegularExpressions.Regex.Replace(request.Cpf, @"\D", "")
            : null;

        // Verificar unicidade do CPF/CNPJ se mudou
        if (!string.IsNullOrWhiteSpace(normalizedCpf) && normalizedCpf != customer.Cpf)
        {
            var cpfExists = await _dbContext.Customers
                .AnyAsync(c => c.TenantId == tenantId && c.Cpf == normalizedCpf && c.Id != id && c.DeletedAt == null, cancellationToken);

            if (cpfExists)
            {
                return Conflict(new { message = "CPF/CNPJ já cadastrado neste tenant." });
            }
        }

        var isRelational = _dbContext.Database.IsRelational();
        await using var transaction = isRelational ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            customer.Name = request.Name.Trim();
            customer.Cpf = normalizedCpf;
            customer.Rg = request.Rg?.Trim();
            customer.BirthDate = request.BirthDate;
            customer.Gender = request.Gender?.Trim();
            customer.Email = request.Email?.Trim().ToLowerInvariant();
            customer.Phone = request.Phone?.Trim();
            customer.Whatsapp = request.Whatsapp?.Trim();
            customer.Address = request.Address?.Trim();
            customer.Tags = request.Tags;
            customer.Notes = request.Notes?.Trim();
            customer.InsuranceId = request.InsuranceId;
            customer.CustomerType = request.CustomerType?.Trim() ?? customer.CustomerType;
            customer.UpdatedAt = DateTimeOffset.UtcNow;

            _dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OccurredAt = DateTimeOffset.UtcNow,
                ActorUserId = actorUserId,
                BranchId = customer.OriginBranchId,
                Action = "customer.updated",
                EntityType = "Customer",
                EntityId = customer.Id,
                Source = "CustomersController.Update",
                Metadata = System.Text.Json.JsonSerializer.Serialize(new
                {
                    customer.Name,
                    customer.Cpf
                })
            });

            await _dbContext.SaveChangesAsync(cancellationToken);

            if (transaction != null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("ux_customers_tenant_cpf") == true || ex.Message.Contains("ux_customers_tenant_cpf"))
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            return Conflict(new { message = "CPF/CNPJ já cadastrado neste tenant." });
        }
        catch
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }

        var dto = new CustomerDto
        {
            Id = customer.Id,
            TenantId = customer.TenantId,
            OriginBranchId = customer.OriginBranchId,
            Name = customer.Name,
            Cpf = customer.Cpf,
            Rg = customer.Rg,
            BirthDate = customer.BirthDate,
            Gender = customer.Gender,
            Email = customer.Email,
            Phone = customer.Phone,
            Whatsapp = customer.Whatsapp,
            Address = customer.Address,
            Tags = customer.Tags,
            Notes = customer.Notes,
            InsuranceId = customer.InsuranceId,
            CustomerType = customer.CustomerType,
            CreatedAt = customer.CreatedAt,
            UpdatedAt = customer.UpdatedAt
        };

        return Ok(dto);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(Permissions.Customers.Delete)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return NotFound(new { message = "Cliente não encontrado." });
        }

        customer.DeletedAt = DateTimeOffset.UtcNow;
        customer.UpdatedAt = DateTimeOffset.UtcNow;

        _dbContext.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OccurredAt = DateTimeOffset.UtcNow,
            ActorUserId = actorUserId,
            BranchId = customer.OriginBranchId,
            Action = "customer.deleted",
            EntityType = "Customer",
            EntityId = customer.Id,
            Source = "CustomersController.Delete"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreateCustomerRequest(
    string Name,
    string? Cpf,
    string? Rg,
    DateOnly? BirthDate,
    string? Gender,
    string? Email,
    string? Phone,
    string? Whatsapp,
    string? Address,
    string[]? Tags,
    string? Notes,
    Guid? OriginBranchId,
    Guid? InsuranceId,
    string? CustomerType
);

public record UpdateCustomerRequest(
    string Name,
    string? Cpf,
    string? Rg,
    DateOnly? BirthDate,
    string? Gender,
    string? Email,
    string? Phone,
    string? Whatsapp,
    string? Address,
    string[]? Tags,
    string? Notes,
    Guid? InsuranceId,
    string? CustomerType
);
