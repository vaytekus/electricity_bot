using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;
using FluentValidation;

namespace ElecticityBot.App.Common.Behaviors;

public class ValidationQueryHandlerDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    IValidator<TQuery>? validator = null) : IQueryHandler<TQuery, TResult>
{
    public async Task<Result<TResult>> HandleAsync(TQuery query, CancellationToken ct)
    {
        if (validator is null)
        {
            return await inner.HandleAsync(query, ct);
        }

        var validateResult = await validator.ValidateAsync(query, ct);

        if (!validateResult.IsValid)
        {
            var errors = string.Join("; ", validateResult.Errors.Select(e => e.ErrorMessage));
            return Result<TResult>.Failure(errors);
        }

        return await inner.HandleAsync(query, ct);
    }
}
