using System;

namespace OticaSaas.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid UserId { get; }
}
