using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Common.Interfaces;

public interface ICommandHandler<TCommand>
{
    Task<Result> HandleAsync(TCommand command, CancellationToken ct);
}
