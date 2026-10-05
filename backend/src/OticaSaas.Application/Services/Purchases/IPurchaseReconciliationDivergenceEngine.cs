using OticaSaas.Application.Services.Purchases.Models;

namespace OticaSaas.Application.Services.Purchases
{
    public interface IPurchaseReconciliationDivergenceEngine
    {
        ReconciliationDivergenceResult Detect(PurchaseReconciliationSnapshot snapshot);
    }
}
