namespace OnlineStore.Application.Reports;

public interface IOrderReportStore
{
    Task SaveAsync(IReadOnlyCollection<OrderReport> reports, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderReport>> LoadAsync(CancellationToken cancellationToken = default);
}
