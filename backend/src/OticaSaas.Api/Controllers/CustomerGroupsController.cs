using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
public sealed class CustomerGroupsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CustomerGroupsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
}
