using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;
using FluentValidation;

namespace ElecticityBot.App.Common.Behaviors;

public class ValidationCommandHandlerDecorator<TCommand>(
    ICommandHandler<TCommand> inner,
    IValidator<TCommand>? validator = null) : ICommandHandler<TCommand>
{
    public async Task<Result> HandleAsync(TCommand command, CancellationToken ct)
    {
        if (validator is null)
        {
            return await inner.HandleAsync(command, ct);
        }

        var validateResult = await validator.ValidateAsync(command, ct);

        if (!validateResult.IsValid)
        {
            var errors = string.Join("; ", validateResult.Errors.Select(e => e.ErrorMessage));
            return Result.Failure(errors);
        }

        return await inner.HandleAsync(command, ct);
    }
}
