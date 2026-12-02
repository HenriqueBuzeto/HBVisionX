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

        var cleanEmail = request.Email.Trim().ToLowerInvariant();

        var identifier = !string.IsNullOrWhiteSpace(request.CompanyCode) 
            ? request.CompanyCode.Trim().ToLowerInvariant() 
            : (!string.IsNullOrWhiteSpace(request.TenantSlug) ? request.TenantSlug.Trim().ToLowerInvariant() : null);

        Guid? targetTenantId = request.TenantId;
        if (targetTenantId == null && !string.IsNullOrWhiteSpace(identifier))
        {
            var tenant = await _dbContext.Tenants
                .AsNoTracking()
                .FirstOrDefaultAsync(t => (t.DomainSlug != null && t.DomainSlug.ToLower() == identifier) || 
                                          (t.CnpjRoot != null && t.CnpjRoot.ToLower() == identifier) ||
                                          t.Name.ToLower() == identifier, cancellationToken);
            if (tenant != null)
            {
                targetTenantId = tenant.Id;
            }
        }



        if (targetTenantId == null && Request.Headers.TryGetValue("X-Tenant-Id", out var headerVals) && Guid.TryParse(headerVals.FirstOrDefault(), out var headerTid))
        {
            targetTenantId = headerTid;
        }

        var usersQuery = _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Email.ToLower() == cleanEmail && u.DeletedAt == null);

        if (targetTenantId.HasValue && targetTenantId.Value != Guid.Empty)
        {
            usersQuery = usersQuery.Where(u => u.TenantId == targetTenantId.Value);
        }

        var candidateUsers = await usersQuery.ToListAsync(cancellationToken);

        if (candidateUsers.Count == 0)
        {
            return Unauthorized(new { message = "Credenciais inválidas." });
        }

        // Validar hash de senha com BCrypt estrito entre os usuários encontrados
        var validUsers = candidateUsers
            .Where(u => !string.IsNullOrWhiteSpace(u.PasswordHash) && PasswordHasher.Verify(request.Password, u.PasswordHash))
            .ToList();

        if (validUsers.Count == 0)
        {
            _logger.LogWarning("Falha de autenticação para {Email}: credenciais inválidas.", cleanEmail);
            return Unauthorized(new { message = "Credenciais inválidas." });
        }

        if (validUsers.Count != 1 || (!string.IsNullOrWhiteSpace(identifier) && !targetTenantId.HasValue))
            return Unauthorized(new { message = "Informe a empresa correta para autenticação." });
        var user = validUsers[0];



        // Validar se o usuário está ativo
        if (!string.IsNullOrWhiteSpace(user.Status) && user.Status.ToLowerInvariant() != "active")
        {
            _logger.LogWarning("Usuário {Email} inativo. Status: {Status}", cleanEmail, user.Status);
            return Unauthorized(new { message = "Usuário inativo." });
        }

        // Validar se o usuário não está bloqueado
        if (user.IsLocked)
        {
            return Unauthorized(new { message = "Usuário bloqueado." });
        }

        if (user.MfaEnabled)
        {
            var challenge = await _serviceProvider.GetRequiredService<StaffMfaService>().ChallengeAsync(user,cancellationToken);
            if (challenge == null) return StatusCode(403,new { code = "MFA_RECOVERY_REQUIRED", message = "MFA temporariamente bloqueado ou não configurado. Procure o suporte." });
            return Ok(new { requiresMfa = true, mfaToken = challenge });
        }

        return await IssueSessionAsync(user,false,cancellationToken);
    }

    private async Task<IActionResult> IssueSessionAsync(User user, bool mfaVerified, CancellationToken cancellationToken)
    {
        // Buscar perfis do usuário para determinar role
        var userProfiles = await _dbContext.UserProfiles
            .Include(up => up.Profile)
            .Where(up => up.UserId == user.Id && up.TenantId == user.TenantId)
            .ToListAsync(cancellationToken);

        // Determinar role canônica baseado nos perfis
        string role = DetermineRole(user, userProfiles);

        var (accessToken, expiresAt) = _jwtTokenService.CreateAccessToken(user.Id, user.TenantId, user.Email, role, mfaVerified);
        var refreshToken = JwtTokenService.CreateRefreshToken();

        var refreshTokenEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TenantId = user.TenantId,
            TokenHash = JwtTokenService.HashRefreshToken(refreshToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(14),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.RefreshTokens.Add(refreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        if (mfaVerified) await _serviceProvider.GetRequiredService<StaffMfaService>().MarkVerifiedAsync(refreshTokenEntity,cancellationToken);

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

    [HttpPost("mfa/enroll")]
    [Authorize]
    public async Task<IActionResult> EnrollMfa([FromBody] MfaEnrollmentRequest request,CancellationToken ct)
    {
        var tenant = TenantUserResolver.GetTenantId(User,Request.Headers);
        var actor = TenantUserResolver.GetUserId(User);
        var user = await _dbContext.Users.SingleOrDefaultAsync(u=>u.Id==actor && u.TenantId==tenant && u.DeletedAt==null,ct);
        if (user == null || user.MfaEnabled || user.IsLocked || user.Status != "active" || !PasswordHasher.Verify(request.Password,user.PasswordHash)) return Forbid();
        var secret = await _serviceProvider.GetRequiredService<StaffMfaService>().BeginEnrollmentAsync(user,ct);
        if (secret == null) return Conflict(new { message = "Cadastro MFA indisponível." });
        Response.Headers.CacheControl = "no-store";
        return Ok(new { secret, issuer = "HBVisionX", account = user.Email });
    }

    [HttpPost("mfa/confirm")]
    [Authorize]
    public async Task<IActionResult> ConfirmMfa([FromBody] MfaConfirmRequest request,CancellationToken ct)
    {
        var tenant = TenantUserResolver.GetTenantId(User,Request.Headers);
        var actor = TenantUserResolver.GetUserId(User);
        await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
        var user = await _dbContext.Users.SingleOrDefaultAsync(u=>u.Id==actor && u.TenantId==tenant && u.DeletedAt==null,ct);
        if (user == null || user.MfaEnabled || user.IsLocked || user.Status != "active") return Forbid();
        var verified = await _serviceProvider.GetRequiredService<StaffMfaService>().ConfirmEnrollmentAsync(user,request.TotpCode,ct);
        if (!verified) { await tx.CommitAsync(ct); return BadRequest(new { message = "Código inválido, expirado ou bloqueado." }); }
        user.MfaEnabled = true;
        user.AuthRevision++;
        await _dbContext.RefreshTokens.Where(t=>t.TenantId==tenant && t.UserId==actor && t.RevokedAt==null)
            .ExecuteUpdateAsync(s=>s.SetProperty(t=>t.RevokedAt,(DateTimeOffset?)DateTimeOffset.UtcNow),ct);
        await _dbContext.SaveChangesAsync(ct);
        var result = await IssueSessionAsync(user,true,ct);
        await tx.CommitAsync(ct);
        return result;
    }

    [HttpPost("mfa/verify")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyMfa([FromBody] MfaVerifyRequest request,CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.MfaToken) || request.MfaToken.Length != 64) return Unauthorized();
        await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
        var state = await _serviceProvider.GetRequiredService<StaffMfaService>().VerifyChallengeAsync(request.MfaToken,request.TotpCode,ct);
        if (state == null) { await tx.CommitAsync(ct); return Unauthorized(new { message = "Código MFA inválido ou expirado." }); }
        var user = await _dbContext.Users.SingleOrDefaultAsync(u=>u.Id==state.UserId && u.TenantId==state.TenantId && u.DeletedAt==null,ct);
        if (user == null || !user.MfaEnabled || user.IsLocked || user.Status != "active") return Unauthorized();
        var result = await IssueSessionAsync(user,true,ct);
        await tx.CommitAsync(ct);
        return result;
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest? request, CancellationToken cancellationToken)
    {
        string? tokenStr = request?.RefreshToken;
        if (string.IsNullOrWhiteSpace(tokenStr))
        {
            tokenStr = Request.Cookies["refresh_token"] 
                    ?? Request.Cookies["refreshToken"] 
                    ?? Request.Cookies["__Host-refresh_token"];
        }

        if (string.IsNullOrWhiteSpace(tokenStr))
        {
            return Unauthorized(new { message = "Refresh token ausente." });
        }

        var tokenHash = JwtTokenService.HashRefreshToken(tokenStr);
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var refreshToken = await _dbContext.RefreshTokens.AsNoTracking()
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        if (refreshToken == null || refreshToken.RevokedAt.HasValue || refreshToken.ExpiresAt <= now)
            return Unauthorized(new { message = "Sessão inválida ou expirada." });
        var user = refreshToken.User;
        if (user == null || user.TenantId != refreshToken.TenantId || user.DeletedAt != null || user.IsLocked || !string.Equals(user.Status, "active", StringComparison.OrdinalIgnoreCase))
            return Unauthorized(new { message = "Sessão inválida." });
        var mfa = _serviceProvider.GetRequiredService<StaffMfaService>();
        var mfaVerified = user.MfaEnabled && await mfa.IsVerifiedSessionAsync(refreshToken,cancellationToken);
        if (user.MfaEnabled && !mfaVerified) return Unauthorized(new { message = "Nova autenticação MFA necessária." });
        // Atomic compare-and-set: only one concurrent request can consume a refresh credential.
        var consumed = await _dbContext.RefreshTokens
            .Where(rt => rt.Id == refreshToken.Id && rt.TenantId == refreshToken.TenantId && rt.RevokedAt == null && rt.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(rt => rt.RevokedAt, (DateTimeOffset?)now), cancellationToken);
        if (consumed != 1) return Unauthorized(new { message = "Sessão já renovada." });

        // Buscar perfis do usuário para determinar role
        var userProfiles = await _dbContext.UserProfiles
            .Include(up => up.Profile)
            .Where(up => up.UserId == refreshToken.UserId && up.TenantId == refreshToken.TenantId)
            .ToListAsync(cancellationToken);

        // Determinar role canônica baseado nos perfis
        string role = DetermineRole(user, userProfiles);

        // ROTAÇÃO: Invalida o token atual consumido e gera um novo
        var nextRefreshToken = JwtTokenService.CreateRefreshToken();
        var nextRefreshTokenEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TenantId = user.TenantId,
            TokenHash = JwtTokenService.HashRefreshToken(nextRefreshToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(14),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.RefreshTokens.Add(nextRefreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        if (mfaVerified) await mfa.MarkVerifiedAsync(nextRefreshTokenEntity,cancellationToken);

        await tx.CommitAsync(cancellationToken);

        var (accessToken, expiresAt) = _jwtTokenService.CreateAccessToken(
            refreshToken.UserId,
            refreshToken.TenantId,
            user.Email,
            role, mfaVerified);

        return Ok(new
        {
            data = new
            {
                accessToken,
                accessTokenExpiresInSeconds = (expiresAt - DateTimeOffset.UtcNow).TotalSeconds,
                refreshToken = nextRefreshToken,
                refreshTokenExpiresInSeconds = 14 * 24 * 60 * 60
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

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var refreshTokens = await _dbContext.RefreshTokens
            .Where(rt => rt.TenantId == tenantId && rt.UserId == Guid.Parse(userId) && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var rt in refreshTokens)
        {
            rt.RevokedAt = DateTimeOffset.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }

    [HttpGet("me")]
    [Authorize]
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

        if (user == null || user.IsLocked || !string.Equals(user.Status, "active", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new { message = "Usuário não encontrado." });
        }

        // Buscar perfis do usuário para determinar role
        var userProfiles = await _dbContext.UserProfiles
            .Include(up => up.Profile)
            .Where(up => up.UserId == user.Id && up.TenantId == user.TenantId)
            .ToListAsync(cancellationToken);

        string role = DetermineRole(user, userProfiles);
        var primaryProfile = userProfiles
            .Select(up => up.Profile)
            .FirstOrDefault(p => p != null && !string.IsNullOrWhiteSpace(p.Name));

        string groupName = user.IsTenantDirector
            ? "Diretor"
            : (primaryProfile?.Name ?? user.JobTitle ?? (char.ToUpper(role[0]) + role[1..]));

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
                groupName = groupName,
                jobTitle = user.JobTitle ?? groupName,
                isTenantDirector = user.IsTenantDirector,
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

    [HttpGet("capabilities")]
    [Authorize]
    public async Task<IActionResult> MyCapabilities(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var tenantFeatureService = _serviceProvider.GetRequiredService<TenantFeatureService>();
        var fiscalEnabled = await tenantFeatureService.IsFiscalEnabledAsync(tenantId, cancellationToken);

        return Ok(new
        {
            data = new
            {
                fiscalEnabled = fiscalEnabled,
                nfceEmissionAvailable = false // Phase 2 capability rule: always false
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

            if (string.IsNullOrWhiteSpace(request.TradeName) || string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName) || string.IsNullOrWhiteSpace(request.SecondaryEmail) || string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 12 || System.Text.Encoding.UTF8.GetByteCount(request.Password) > 72 || !System.Text.RegularExpressions.Regex.IsMatch(request.DomainSlug ?? "", "^[a-z0-9][a-z0-9-]{1,61}[a-z0-9]$") || string.IsNullOrWhiteSpace(request.PlanCode))
                return BadRequest(new { code = "INVALID_SIGNUP", message = "Dados de cadastro inválidos. A senha deve ter no mínimo 12 caracteres." });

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

            // Gerar internalEmail e internalEmailDomain
            var internalEmailDomain = $"{request.DomainSlug}.oticasaas.com";
            var internalEmail = $"{request.FirstName.Trim().ToLower().Replace(" ", "")}.{request.LastName.Trim().ToLower().Replace(" ", "")}@{request.DomainSlug}.com";

            // Verificar se email de login gerado já existe no sistema
            var existingUser = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == internalEmail && u.DeletedAt == null, cancellationToken);

            if (existingUser != null)
            {
                _logger.LogWarning("Signup-v2 falhou: email de login já cadastrado {Email}", internalEmail);
                return BadRequest(new { code = "EMAIL_EXISTS", message = "O e-mail de login gerado para esta empresa já está em uso.", details = new { email = internalEmail } });
            }

            await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            // Criar Tenant
            var tenant = new OticaSaas.Domain.Entities.Tenant
            {
                Id = Guid.NewGuid(),
                Name = request.TradeName,
                DomainSlug = request.DomainSlug,
                InternalEmailDomain = internalEmailDomain,
                BillingEmail = request.SecondaryEmail,
                PlanCode = request.PlanCode,
                CnpjRoot = normalizedCnpj.Length >= 8 ? normalizedCnpj.Substring(0, 8) : normalizedCnpj,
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
                Email = internalEmail,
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
                IsTenantDirector = true,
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
                TokenHash = JwtTokenService.HashRefreshToken(refreshToken),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(14),
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.RefreshTokens.Add(refreshTokenEntity);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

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
            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Erro interno ao processar requisição." });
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
        if (string.IsNullOrEmpty(cnpj) || cnpj.Length != 14 || cnpj.Any(c => c < '0' || c > '9'))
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

    private static string DetermineRole(User user, List<UserProfile> userProfiles)
    {
        if (user.IsTenantDirector) return "administrador";

        var profileNames = userProfiles.Select(p => p.Profile?.Name ?? "").ToList();

        if (profileNames.Any(n => n.Contains("Admin", StringComparison.OrdinalIgnoreCase) || n.Contains("Diretor", StringComparison.OrdinalIgnoreCase)))
            return "administrador";
        if (profileNames.Any(n => n.Contains("Gerente", StringComparison.OrdinalIgnoreCase)))
            return "gerente";
        if (profileNames.Any(n => n.Contains("Supervisor", StringComparison.OrdinalIgnoreCase)))
            return "supervisor";
        if (profileNames.Any(n => n.Contains("Controladoria", StringComparison.OrdinalIgnoreCase)))
            return "controladoria";
        if (profileNames.Any(n => n.Contains("Financeiro", StringComparison.OrdinalIgnoreCase)))
            return "financeiro";
        if (profileNames.Any(n => n.Contains("Fiscal", StringComparison.OrdinalIgnoreCase)))
            return "fiscal";
        if (profileNames.Any(n => n.Contains("Vendedor", StringComparison.OrdinalIgnoreCase) || n.Contains("Consultor", StringComparison.OrdinalIgnoreCase)))
            return "vendedor";
        if (profileNames.Any(n => n.Contains("Caixa", StringComparison.OrdinalIgnoreCase)))
            return "caixa";
        if (profileNames.Any(n => n.Contains("Estoque", StringComparison.OrdinalIgnoreCase)))
            return "estoquista";
        if (profileNames.Any(n => n.Contains("Compras", StringComparison.OrdinalIgnoreCase)))
            return "compras";
        if (profileNames.Any(n => n.Contains("Governança", StringComparison.OrdinalIgnoreCase)))
            return "governanca";

        return "atendimento";
    }
}

public record LoginRequest(string Email, string Password, bool RememberMe = false, string? CompanyCode = null, string? TenantSlug = null, Guid? TenantId = null);
public record RefreshRequest(string? RefreshToken = null);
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

public record MfaEnrollmentRequest(string Password);
public record MfaConfirmRequest(string TotpCode);
public record MfaVerifyRequest(string MfaToken,string TotpCode);
