namespace OnlineStore.Domain.Exceptions;

public static class DomainRules
{
    public const string PaymentMatchesOrderTotal = "PaymentMatchesOrderTotal";
    public const string ShippingRequiresAddress = "ShippingRequiresAddress";
}
