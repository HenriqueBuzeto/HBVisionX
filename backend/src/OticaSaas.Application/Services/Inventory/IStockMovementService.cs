using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Services.Inventory;

public interface IStockMovementService
{
    /// <summary>
    /// Registra um movimento de estoque com idempotência garantida e atualização concorrente segura.
    /// Em caso de saldo negativo insuficiente para a operação, retornará um erro INSUFFICIENT_STOCK.
    /// </summary>
    Task<StockMovementResultDto> RecordMovementAsync(StockMovementRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ajusta a quantidade física absoluta de um balanço, calculando o delta dentro do lock pessimista para evitar condições de corrida.
    /// Não altera outras contabilidades (Reservado, Bloqueado, etc).
    /// Caso a nova quantidade física resulte em conflito operacional (ex: Físico &lt; Reservado), retornará um erro.
    /// </summary>
    Task<StockMovementResultDto> AdjustPhysicalQuantityAsync(StockAdjustmentRequestDto request, CancellationToken cancellationToken = default);
}
