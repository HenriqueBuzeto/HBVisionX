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
public sealed class CustomersController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CustomersController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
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
            query = query.Where(c =>
                c.Name.ToLower().Contains(searchTerm) ||
                (c.Cpf != null && c.Cpf.Contains(searchTerm)) ||
                (c.Phone != null && c.Phone.Contains(searchTerm)) ||
                (c.Email != null && c.Email.ToLower().Contains(searchTerm)));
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
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        // Normalizar CPF
        var normalizedCpf = !string.IsNullOrWhiteSpace(request.Cpf)
            ? System.Text.RegularExpressions.Regex.Replace(request.Cpf, @"\D", "")
            : null;

        // Verificar unicidade do CPF
        if (normalizedCpf != null && normalizedCpf.Length == 11)
        {
            var cpfExists = await _dbContext.Customers
                .AnyAsync(c => c.TenantId == tenantId && c.Cpf == normalizedCpf && c.DeletedAt == null, cancellationToken);

            if (cpfExists)
            {
                return BadRequest(new { message = "CPF já cadastrado neste tenant." });
            }
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OriginBranchId = request.OriginBranchId,
            Name = request.Name,
            Cpf = normalizedCpf,
            Rg = request.Rg,
            BirthDate = request.BirthDate,
            Gender = request.Gender,
            Email = request.Email,
            Phone = request.Phone,
            Whatsapp = request.Whatsapp,
            Address = request.Address,
            Tags = request.Tags,
            Notes = request.Notes,
            InsuranceId = request.InsuranceId,
            CustomerType = request.CustomerType,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Customers.Add(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);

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
    public async Task<ActionResult<CustomerDto>> Update(Guid id, [FromBody] UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return NotFound(new { message = "Cliente não encontrado." });
        }

        // Normalizar CPF
        var normalizedCpf = !string.IsNullOrWhiteSpace(request.Cpf)
            ? System.Text.RegularExpressions.Regex.Replace(request.Cpf, @"\D", "")
            : null;

        // Verificar unicidade do CPF se mudou
        if (normalizedCpf != null && normalizedCpf.Length == 11 && normalizedCpf != customer.Cpf)
        {
            var cpfExists = await _dbContext.Customers
                .AnyAsync(c => c.TenantId == tenantId && c.Cpf == normalizedCpf && c.Id != id && c.DeletedAt == null, cancellationToken);

            if (cpfExists)
            {
                return BadRequest(new { message = "CPF já cadastrado neste tenant." });
            }
        }

        customer.Name = request.Name;
        customer.Cpf = normalizedCpf;
        customer.Rg = request.Rg;
        customer.BirthDate = request.BirthDate;
        customer.Gender = request.Gender;
        customer.Email = request.Email;
        customer.Phone = request.Phone;
        customer.Whatsapp = request.Whatsapp;
        customer.Address = request.Address;
        customer.Tags = request.Tags;
        customer.Notes = request.Notes;
        customer.InsuranceId = request.InsuranceId;
        customer.CustomerType = request.CustomerType;
        customer.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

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
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return NotFound(new { message = "Cliente não encontrado." });
        }

        customer.DeletedAt = DateTimeOffset.UtcNow;
        customer.UpdatedAt = DateTimeOffset.UtcNow;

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
