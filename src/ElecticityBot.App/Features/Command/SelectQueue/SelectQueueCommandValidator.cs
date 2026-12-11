using FluentValidation;

namespace ElecticityBot.App.Features.Command.SelectQueue;

public class SelectQueueCommandValidator : AbstractValidator<SelectQueueCommand>
{
    private static readonly string[] ValidQueues =
    [
        "1.1", "1.2", "2.1", "2.2", "3.1", "3.2",
        "4.1", "4.2", "5.1", "5.2", "6.1", "6.2"
    ];

    public SelectQueueCommandValidator()
    {
        RuleFor(x => x.ChatId)
            .GreaterThan(0)
            .WithMessage("ChatId must be greater than 0");

        RuleFor(x => x.QueueId)
            .NotEmpty()
            .WithMessage("QueueId must be specified")
            .Must(q => ValidQueues.Contains(q)).WithMessage("queue not available");
    }
}
