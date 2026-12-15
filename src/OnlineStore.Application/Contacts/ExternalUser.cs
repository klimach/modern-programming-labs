namespace OnlineStore.Application.Contacts;

// A contact from an external directory, not a store customer: it has no address, orders or validation rules.
public sealed record ExternalUser(int Id, string Name, string Email);
