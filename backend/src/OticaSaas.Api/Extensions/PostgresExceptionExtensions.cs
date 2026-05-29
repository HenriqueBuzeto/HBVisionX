using Microsoft.EntityFrameworkCore;
using Npgsql;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Extensions;

/// <summary>
/// Métodos de extensão para tratamento de exceções do PostgreSQL.
/// </summary>
public static class PostgresExceptionExtensions
{
    /// <summary>
    /// Verifica se a exceção é uma violação de restrição UNIQUE.
    /// </summary>
    /// <param name="ex">Exceção do Entity Framework.</param>
    /// <param name="constraintName">Nome da restrição (opcional).</param>
    /// <returns>True se for violação de UNIQUE, caso contrário False.</returns>
    public static bool IsUniqueViolation(
        this DbUpdateException ex,
        string? constraintName = null)
    {
        if (ex.InnerException is not PostgresException pg)
            return false;
        if (pg.SqlState != PostgresErrorCodes.UniqueViolation)
            return false;
        if (constraintName is null)
            return true;
        return string.Equals(pg.ConstraintName, constraintName, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifica se a exceção é uma violação de restrição FOREIGN KEY.
    /// </summary>
    /// <param name="ex">Exceção do Entity Framework.</param>
    /// <param name="constraintName">Nome da restrição (opcional).</param>
    /// <returns>True se for violação de FOREIGN KEY, caso contrário False.</returns>
    public static bool IsForeignKeyViolation(
        this DbUpdateException ex,
        string? constraintName = null)
    {
        if (ex.InnerException is not PostgresException pg)
            return false;
        if (pg.SqlState != PostgresErrorCodes.ForeignKeyViolation)
            return false;
        if (constraintName is null)
            return true;
        return string.Equals(pg.ConstraintName, constraintName, StringComparison.Ordinal);
    }
}
