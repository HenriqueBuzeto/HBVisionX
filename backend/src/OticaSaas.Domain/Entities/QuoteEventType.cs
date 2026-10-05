namespace OticaSaas.Domain.Entities;

public enum QuoteEventType
{
    Created = 1,
    Edited = 2,
    StatusChanged = 3,
    ValidityChanged = 4,
    DiscountChanged = 5,
    Canceled = 6,
    Sent = 7
}
