using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Common;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        AppDbContext dbContext,
        JwtTokenService jwtTokenService,
        IServiceProvider serviceProvider,
        ILogger<AuthController> logger)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    [HttpGet("test")]
    [AllowAnonymous]
    public IActionResult Test()
    {
        Console.WriteLine("[Test Endpoint] Reached");
        return Ok(new { message = "Test endpoint reached", timestamp = DateTime.UtcNow });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized(new { message = "Credenciais inválidas." });
        }

        var user = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == request.Email && u.DeletedAt == null, cancellationToken);

        if (user == null)
        {
            return Unauthorized(new { message = "Credenciais inválidas." });
        }

        // Validar senha com BCrypt
        if (!PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Credenciais inválidas." });
        }

        // Validar se o usuário está ativo
        if (user.Status != "active")
        {
            return Unauthorized(new { message = "Usuário inativo." });
        }

        // Validar se o usuário não está bloqueado
        if (user.IsLocked)
        {
            return Unauthorized(new { message = "Usuário bloqueado." });
        }

        // Buscar perfis do usuário para determinar role
        var userProfiles = await _dbContext.UserProfiles
            .Include(up => up.Profile)
            .Where(up => up.UserId == user.Id && up.TenantId == user.TenantId)
            .ToListAsync(cancellationToken);

        // Determinar role baseado nos perfis
        string role = "atendimento"; // default
        if (userProfiles.Any(up => up.Profile.Name == "Admin Master" || up.Profile.Name == "Admin"))
        {
            role = "administrador";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Gerente"))
        {
            role = "gerente";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Financeiro"))
        {
            role = "financeiro";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Fiscal"))
        {
            role = "fiscal";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Vendedor"))
        {
            role = "vendedor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Caixa"))
        {
            role = "caixa";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Balconista"))
        {
            role = "recepcao";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Supervisor"))
        {
            role = "supervisor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Auditor"))
        {
            role = "auditor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Leitura"))
        {
            role = "leitura";
        }

        var (accessToken, expiresAt) = _jwtTokenService.CreateAccessToken(user.Id, user.TenantId, user.Email, role);
        var refreshToken = JwtTokenService.CreateRefreshToken();

        var refreshTokenEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TenantId = user.TenantId,
            TokenHash = refreshToken,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(14),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.RefreshTokens.Add(refreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            data = new
            {
                accessToken,
                accessTokenExpiresInSeconds = (expiresAt - DateTimeOffset.UtcNow).TotalSeconds,
                refreshToken,
                refreshTokenExpiresInSeconds = 14 * 24 * 60 * 60,
                user = new
                {
                    id = user.Id,
                    email = user.Email,
                    name = user.Name,
                    tenantId = user.TenantId,
                    branchId = user.PrimaryBranchId?.ToString() ?? "Matriz",
                    role = role
                }
            }
        });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken cancellationToken)
    {
        var refreshToken = await _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == request.RefreshToken && rt.RevokedAt == null, cancellationToken);

        if (refreshToken == null || refreshToken.ExpiresAt < DateTimeOffset.UtcNow)
        {
            return Unauthorized(new { message = "Refresh token inválido ou expirado." });
        }

        // Buscar perfis do usuário para determinar role
        var userProfiles = await _dbContext.UserProfiles
            .Include(up => up.Profile)
            .Where(up => up.UserId == refreshToken.UserId && up.TenantId == refreshToken.TenantId)
            .ToListAsync(cancellationToken);

        // Determinar role baseado nos perfis
        string role = "atendimento"; // default
        if (userProfiles.Any(up => up.Profile.Name == "Admin Master" || up.Profile.Name == "Admin"))
        {
            role = "administrador";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Gerente"))
        {
            role = "gerente";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Financeiro"))
        {
            role = "financeiro";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Fiscal"))
        {
            role = "fiscal";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Vendedor"))
        {
            role = "vendedor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Caixa"))
        {
            role = "caixa";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Balconista"))
        {
            role = "recepcao";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Supervisor"))
        {
            role = "supervisor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Auditor"))
        {
            role = "auditor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Leitura"))
        {
            role = "leitura";
        }

        var (accessToken, expiresAt) = _jwtTokenService.CreateAccessToken(
            refreshToken.UserId,
            refreshToken.TenantId,
            refreshToken.User.Email,
            role);

        // Não invalidar o refresh token existente para evitar problemas de concorrência
        // O frontend pode fazer múltiplas requisições simultâneas com o mesmo refresh token

        return Ok(new
        {
            data = new
            {
                accessToken,
                accessTokenExpiresInSeconds = (expiresAt - DateTimeOffset.UtcNow).TotalSeconds,
                refreshToken = request.RefreshToken,
                refreshTokenExpiresInSeconds = (refreshToken.ExpiresAt - DateTimeOffset.UtcNow).TotalSeconds
            }
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirst("sub")?.Value
                    ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var refreshTokens = await _dbContext.RefreshTokens
            .Where(rt => rt.UserId == Guid.Parse(userId) && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var rt in refreshTokens)
        {
            rt.RevokedAt = DateTimeOffset.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst("sub")?.Value
                    ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var tenantId = User.FindFirst("tenant_id")?.Value;

        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(tenantId))
        {
            return Unauthorized();
        }

        var user = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == Guid.Parse(userId) && u.TenantId == Guid.Parse(tenantId) && u.DeletedAt == null, cancellationToken);

        if (user == null)
        {
            return NotFound(new { message = "Usuário não encontrado." });
        }

        // Buscar perfis do usuário para determinar role
        var userProfiles = await _dbContext.UserProfiles
            .Include(up => up.Profile)
            .Where(up => up.UserId == user.Id && up.TenantId == user.TenantId)
            .ToListAsync(cancellationToken);

        // Determinar role baseado nos perfis
        string role = "atendimento"; // default
        if (userProfiles.Any(up => up.Profile.Name == "Admin Master" || up.Profile.Name == "Admin"))
        {
            role = "administrador";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Gerente"))
        {
            role = "gerente";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Financeiro"))
        {
            role = "financeiro";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Fiscal"))
        {
            role = "fiscal";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Vendedor"))
        {
            role = "vendedor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Caixa"))
        {
            role = "caixa";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Balconista"))
        {
            role = "recepcao";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Supervisor"))
        {
            role = "supervisor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Auditor"))
        {
            role = "auditor";
        }
        else if (userProfiles.Any(up => up.Profile.Name == "Leitura"))
        {
            role = "leitura";
        }

        // Buscar branchId do usuário
        string branchId = user.PrimaryBranchId?.ToString() ?? "Matriz";

        return Ok(new
        {
            data = new
            {
                id = user.Id,
                email = user.Email,
                name = user.Name,
                tenantId = user.TenantId,
                role = role,
                branchId = branchId,
                branchScopeMode = "local",
                allowedBranchIds = new[] { branchId },
                isPortalOwner = false
            }
        });
    }

    [HttpGet("permissions/my")]
    [Authorize]
    public async Task<IActionResult> MyPermissions(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst("sub")?.Value;
        var tenantId = User.FindFirst("tenant_id")?.Value;

        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(tenantId))
        {
            return Unauthorized();
        }

        var permissionService = _serviceProvider.GetRequiredService<IPermissionService>();
        var permissions = await permissionService.GetUserPermissionsAsync(
            Guid.Parse(userId),
            Guid.Parse(tenantId));

        var permissionCodes = permissions
            .Where(p => p.Value)
            .Select(p => p.Key)
            .ToList();

        return Ok(new
        {
            data = new
            {
                permissions = permissionCodes
            }
        });
    }

    [HttpPost("signup-v2")]
    [AllowAnonymous]
    public async Task<IActionResult> SignupV2([FromBody] SignupV2Request request, CancellationToken cancellationToken)
    {
        try
        {
            if (!request.AcceptTerms)
            {
                _logger.LogWarning("Signup-v2 falhou: termos não aceitos");
                return BadRequest(new { code = "TERMS_NOT_ACCEPTED", message = "É necessário aceitar os termos de uso." });
            }

            // Normalizar dados
            var normalizedCnpj = NormalizeCnpj(request.Cnpj);
            var normalizedCpf = request.Cpf != null ? NormalizeCpf(request.Cpf) : null;
            var normalizedPhone = request.Phone != null ? NormalizePhone(request.Phone) : null;
            var normalizedWhatsapp = request.Whatsapp != null ? NormalizePhone(request.Whatsapp) : null;

            // Validar CNPJ
            if (!IsValidCnpj(normalizedCnpj))
            {
                _logger.LogWarning("Signup-v2 falhou: CNPJ inválido {Cnpj}", normalizedCnpj);
                return BadRequest(new { code = "INVALID_CNPJ", message = "CNPJ inválido.", details = new { cnpj = normalizedCnpj } });
            }

            // Verificar se domainSlug já existe
            var existingTenant = await _dbContext.Tenants
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.DomainSlug == request.DomainSlug, cancellationToken);

            if (existingTenant != null)
            {
                _logger.LogWarning("Signup-v2 falhou: domainSlug já existe {DomainSlug}", request.DomainSlug);
                return BadRequest(new { code = "DOMAIN_SLUG_EXISTS", message = "Domínio já está em uso.", details = new { domainSlug = request.DomainSlug } });
            }

            // Verificar se email já existe
            var existingUser = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == request.SecondaryEmail && u.DeletedAt == null, cancellationToken);

            if (existingUser != null)
            {
                _logger.LogWarning("Signup-v2 falhou: email já cadastrado {Email}", request.SecondaryEmail);
                return BadRequest(new { code = "EMAIL_EXISTS", message = "Email já cadastrado.", details = new { email = request.SecondaryEmail } });
            }

            // Gerar internalEmail e internalEmailDomain
            var internalEmailDomain = $"{request.DomainSlug}.oticasaas.com";
            var internalEmail = $"{request.FirstName.ToLower()}.{request.LastName.ToLower()}@{internalEmailDomain}";

            // Criar Tenant
            var tenant = new OticaSaas.Domain.Entities.Tenant
            {
                Id = Guid.NewGuid(),
                Name = request.TradeName,
                Status = "active",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.Tenants.Add(tenant);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Criar Branch Matriz
            var branch = new OticaSaas.Domain.Entities.Branch
            {
                Id = Guid.NewGuid(),
                TenantId = tenant.Id,
                Name = "Matriz",
                Code = "001",
                Cnpj = normalizedCnpj,
                Address = null,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.Branches.Add(branch);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Criar User admin
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            var user = new OticaSaas.Domain.Entities.User
            {
                Id = Guid.NewGuid(),
                TenantId = tenant.Id,
                Email = request.SecondaryEmail,
                Name = $"{request.FirstName} {request.LastName}",
                FirstName = request.FirstName,
                LastName = request.LastName,
                SecondaryEmail = request.SecondaryEmail,
                Phone = normalizedPhone,
                Cpf = normalizedCpf,
                JobTitle = request.JobTitle ?? "Administrador",
                PrimaryBranchId = branch.Id,
                IsPdvUser = true,
                IsBackofficeUser = true,
                PasswordHash = passwordHash,
                MustChangePassword = false,
                MfaEnabled = false,
                IsLocked = false,
                InvalidLoginAttempts = 0,
                Status = "active",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // No signup-v2, o usuário criado é sempre administrador
            string role = "administrador";

            // Gerar tokens JWT
            var (accessToken, expiresAt) = _jwtTokenService.CreateAccessToken(user.Id, tenant.Id, user.Email, role);
            var refreshToken = JwtTokenService.CreateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                TenantId = tenant.Id,
                TokenHash = refreshToken,
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(14),
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.RefreshTokens.Add(refreshTokenEntity);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                data = new
                {
                    auth = new
                    {
                        accessToken,
                        accessTokenExpiresInSeconds = (expiresAt - DateTimeOffset.UtcNow).TotalSeconds,
                        refreshToken,
                        refreshTokenExpiresInSeconds = 14 * 24 * 60 * 60,
                        user = new
                        {
                            id = user.Id,
                            email = user.Email,
                            name = user.Name,
                            tenantId = tenant.Id,
                            branchId = branch.Id,
                            role = role
                        }
                    },
                    internalEmail,
                    internalEmailDomain,
                    domainSlug = tenant.DomainSlug,
                    planCode = tenant.PlanCode
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Signup-v2 falhou: erro interno ao processar requisição");
            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Erro interno ao processar requisição.", details = new { exception = ex.Message } });
        }
    }

    private static string NormalizeCnpj(string cnpj)
    {
        return cnpj.Replace(".", "").Replace("-", "").Replace("/", "").Trim();
    }

    private static string NormalizeCpf(string cpf)
    {
        return cpf.Replace(".", "").Replace("-", "").Trim();
    }

    private static string NormalizePhone(string phone)
    {
        return phone.Replace("(", "").Replace(")", "").Replace("-", "").Replace(" ", "").Trim();
    }

    private static bool IsValidCnpj(string cnpj)
    {
        if (string.IsNullOrEmpty(cnpj) || cnpj.Length != 14)
            return false;

        if (cnpj.All(c => c == '0'))
            return false;

        // Validação do CNPJ
        int[] multiplicadores1 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        int[] multiplicadores2 = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };

        var tempCnpj = cnpj.Substring(0, 12);
        var soma = 0;

        for (int i = 0; i < 12; i++)
            soma += int.Parse(tempCnpj[i].ToString()) * multiplicadores1[i];

        var resto = soma % 11;
        var digito1 = resto < 2 ? 0 : 11 - resto;

        tempCnpj += digito1;
        soma = 0;

        for (int i = 0; i < 13; i++)
            soma += int.Parse(tempCnpj[i].ToString()) * multiplicadores2[i];

        resto = soma % 11;
        var digito2 = resto < 2 ? 0 : 11 - resto;

        return cnpj.EndsWith(digito1.ToString() + digito2.ToString());
    }
}

public record LoginRequest(string Email, string Password, bool RememberMe = false);
public record RefreshRequest(string RefreshToken);
public record LogoutRequest();
public record SignupV2Request(
    string TradeName,
    string LegalName,
    string Cnpj,
    string? StateRegistration,
    string? Phone,
    string? Segment,
    int? BranchCount,
    string DomainSlug,
    string FirstName,
    string LastName,
    string? Cpf,
    string SecondaryEmail,
    string? Whatsapp,
    string? JobTitle,
    string Password,
    string PlanCode,
    bool AcceptTerms
);
