using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Common.Interfaces;

public interface IScheduleParserService
{
    Task<IReadOnlyList<ParsedScheduleResult>> ParseAsync(byte[] htmlBytes, CancellationToken ct);
}
