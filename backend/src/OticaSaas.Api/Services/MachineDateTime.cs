using System;
using OticaSaas.Application.Common.Interfaces;

namespace OticaSaas.Api.Services;

public class MachineDateTime : IDateTime
{
    public DateTime Now => DateTime.UtcNow;
}
