namespace OnlineStore.Domain.ValueObjects;

public sealed record Address(string City, string Street, string Building, string PostalCode)
{
    private const int PostalCodeLength = 5;

    public string City { get; init; } = !string.IsNullOrWhiteSpace(City)
        ? City
        : throw new ArgumentException("City cannot be empty.", nameof(City));

    public string Street { get; init; } = !string.IsNullOrWhiteSpace(Street)
        ? Street
        : throw new ArgumentException("Street cannot be empty.", nameof(Street));

    public string Building { get; init; } = !string.IsNullOrWhiteSpace(Building)
        ? Building
        : throw new ArgumentException("Building cannot be empty.", nameof(Building));

    public string PostalCode { get; init; } = PostalCode is { Length: PostalCodeLength } && PostalCode.All(char.IsAsciiDigit)
        ? PostalCode
        : throw new ArgumentException($"Postal code must contain {PostalCodeLength} digits.", nameof(PostalCode));

    public override string ToString() => $"{Street} {Building}, {City}, {PostalCode}";
}
