using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Features.Command.SelectQueue;

public class SelectQueueCommandHandler(IUserRepository userRepository) : ICommandHandler<SelectQueueCommand>
{
    public async Task<Result> HandleAsync(SelectQueueCommand command, CancellationToken ct)
    {
        var user = await userRepository.GetByChatIdAsync(command.ChatId, ct);

        if (user is null)
        {
            return Result.Failure("Users didn't find");
        }

        user.QueueId = command.QueueId;
        await userRepository.UpdateAsync(user, ct);
        return Result.Success();
    }
}
