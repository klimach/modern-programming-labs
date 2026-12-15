namespace OnlineStore.Domain.ValueObjects;

public sealed record PaymentReceipt(string TransactionId, string PaymentMethod, decimal Amount)
{
    public string TransactionId { get; init; } = !string.IsNullOrWhiteSpace(TransactionId)
        ? TransactionId
        : throw new ArgumentException("Transaction id cannot be empty.", nameof(TransactionId));

    public string PaymentMethod { get; init; } = !string.IsNullOrWhiteSpace(PaymentMethod)
        ? PaymentMethod
        : throw new ArgumentException("Payment method cannot be empty.", nameof(PaymentMethod));

    public decimal Amount { get; init; } = Amount > 0
        ? Amount
        : throw new ArgumentOutOfRangeException(nameof(Amount), "Payment amount must be greater than zero.");
}
