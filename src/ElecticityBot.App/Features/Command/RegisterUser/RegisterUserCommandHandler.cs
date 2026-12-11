using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;
using ElecticityBot.App.Domain;

namespace ElecticityBot.App.Features.Command.RegisterUser;

public class RegisterUserCommandHandler(IUserRepository userRepository) : ICommandHandler<RegisterUserCommand>
{
    public async Task<Result> HandleAsync(RegisterUserCommand command, CancellationToken ct)
    {
        var existingUser = await userRepository.GetByChatIdAsync(command.ChatId, ct);

        if (existingUser is not null)
        {
            if (!existingUser.IsActive)
            {
                existingUser.IsActive = true;
                await userRepository.UpdateAsync(existingUser, ct);
            }

            return Result.Success();
        }

        var newUser = new User
        {
            TelegramChatId = command.ChatId, QueueId = null, IsActive = true, CreatedAt = DateTime.UtcNow,
        };

        await userRepository.AddAsync(newUser, ct);
        return Result.Success();
    }
}
