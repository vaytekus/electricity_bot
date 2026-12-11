using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Common.Interfaces;

public interface IQueryHandler<TQuery, TResult>
{
    Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken ct);
}
