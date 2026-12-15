namespace OnlineStore.Api.Contracts;

public sealed record CustomerResponse(Guid Id, string Name, string Email, bool HasAddress);

public sealed record ProductResponse(Guid Id, string Name, decimal Price);
