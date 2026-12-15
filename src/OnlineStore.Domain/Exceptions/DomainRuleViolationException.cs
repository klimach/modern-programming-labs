namespace OnlineStore.Domain.Exceptions;

// Business rules that are not about a single argument or the current status: callers can tell them
// apart from other invalid operations and show the violated rule.
public sealed class DomainRuleViolationException(string rule, string message) : InvalidOperationException(message)
{
    public string Rule { get; } = rule;
}
