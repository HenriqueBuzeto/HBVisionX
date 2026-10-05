using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Domain.Common;

public interface IDatabaseBackupProvider
{
    Task BackupAsync(string targetFilePath, CancellationToken cancellationToken);
    Task RestoreAsync(string sourceFilePath, CancellationToken cancellationToken);
    Task RestoreTablesAsync(string sourceFilePath, System.Collections.Generic.IEnumerable<string> tables, CancellationToken cancellationToken);
    Task RestoreToCustomDbAsync(string sourceFilePath, string targetDbName, CancellationToken cancellationToken);
}
