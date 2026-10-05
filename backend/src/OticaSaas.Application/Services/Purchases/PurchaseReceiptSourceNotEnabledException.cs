using System;

namespace OticaSaas.Application.Services.Purchases
{
    public class PurchaseReceiptSourceNotEnabledException : Exception
    {
        public PurchaseReceiptSourceNotEnabledException(string message) : base(message)
        {
        }
    }
}
