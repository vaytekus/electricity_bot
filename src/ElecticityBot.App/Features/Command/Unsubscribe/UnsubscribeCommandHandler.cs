using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Features.Command.Unsubscribe;

public class UnsubscribeCommandHandler(IUserRepository userRepository): ICommandHandler<UnsubscribeCommand>
{
    public async Task<Result> HandleAsync(UnsubscribeCommand command, CancellationToken ct)
    {
        var user = await userRepository.GetByChatIdAsync(command.ChatId, ct);

        if (user is null)
        {
            return Result.Failure("Subscription not exists");
        }

        if (!user.IsActive)
        {
            return Result.Success();
        }

        user.IsActive = false;
        await userRepository.UpdateAsync(user, ct);
        return Result.Success();
    }
}
