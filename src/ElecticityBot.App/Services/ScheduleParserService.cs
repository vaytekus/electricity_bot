using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using ElecticityBot.App.Common.Interfaces;
using ElecticityBot.App.Common.Models;

namespace ElecticityBot.App.Services;

public class ScheduleParserService(ILogger<ScheduleParserService> logger) : IScheduleParserService
{
    private static readonly Regex TimeRangeRegex = new(@"^\d{2}:\d{2}-\d{2}:\d{2}$", RegexOptions.Compiled);

    public async Task<IReadOnlyList<ParsedScheduleResult>> ParseAsync(byte[] htmlBytes, CancellationToken ct)
    {
        var context = BrowsingContext.New(Configuration.Default);
        var document = await context.OpenAsync(req =>
        {
            req.Content(new MemoryStream(htmlBytes), shouldDispose: true);
            req.Header("Content-Type", "text/html; charset=windows-1251");
        }, ct);

        var scheduleTables = document.QuerySelectorAll("table")
            .Where(t =>
                t.QuerySelectorAll("b")
                    .Any(b => DateOnly.TryParseExact(b.TextContent.Trim(), "dd.MM.yyyy",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
            .ToList();

        if (scheduleTables.Count == 0)
        {
            logger.LogWarning("Schedule table not found");
            return [];
        }

        var results = new List<ParsedScheduleResult>();

        foreach (var scheduleTable in scheduleTables)
        {
            var parsed = ParseTable(scheduleTable);
            results.AddRange(parsed);
        }

        return results;
    }

    private List<ParsedScheduleResult> ParseTable(IElement scheduleTable)
    {
        var rows = scheduleTable.QuerySelectorAll("tr").ToList();

        if (rows.Count < 3)
        {
            logger.LogWarning("Not enough rows: {Count}", rows.Count);
            return [];
        }

        var dateBold = rows[0].QuerySelectorAll("b")
            .FirstOrDefault(b => DateOnly.TryParseExact(b.TextContent.Trim(), "dd.MM.yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out _));

        if (dateBold is null)
            return [];

        if (!DateOnly.TryParseExact(dateBold.TextContent.Trim(), "dd.MM.yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return [];

        var timeSlots = rows[1]
            .QuerySelectorAll("td")
            .Select(td => td.TextContent.Trim())
            .Where(t => TimeRangeRegex.IsMatch(t))
            .ToList();

        if (timeSlots.Count != 48)
            return [];

        var results = new List<ParsedScheduleResult>();

        for (int i = 2; i < rows.Count; i++)
        {
            var row = rows[i];
            var queueId = row.QuerySelector("a > b")?.TextContent.Trim();

            if (string.IsNullOrEmpty(queueId))
                continue;

            var slotCells = row.QuerySelectorAll("td")
                .Where(td =>
                {
                    var style = td.GetAttribute("style") ?? "";
                    return style.Contains("#ff3333", StringComparison.OrdinalIgnoreCase) ||
                        style.Contains("#ffffff", StringComparison.OrdinalIgnoreCase);
                })
                .ToList();

            if (slotCells.Count != 48)
                continue;

            var intervals = ExtractIntervals(slotCells, timeSlots);
            results.Add(new ParsedScheduleResult(queueId, date, intervals));
        }

        return results;
    }

    private static List<OutageInterval> ExtractIntervals(
        List<IElement> slotCells,
        List<string> timeSlots)
    {
        var intervals = new List<OutageInterval>();
        TimeOnly? outageStart = null;

        for (int i = 0; i < slotCells.Count; i++)
        {
            var style = slotCells[i].GetAttribute("style") ?? "";
            var isOutage = style.Contains("#ff3333", StringComparison.OrdinalIgnoreCase);

            if (isOutage && outageStart is null)
            {
                var startStr = timeSlots[i].Split('-')[0];
                if (TimeOnly.TryParse(startStr, out var start))
                    outageStart = start;
            }
            else if (!isOutage && outageStart.HasValue)
            {
                var endStr = timeSlots[i].Split('-')[0];
                if (TimeOnly.TryParse(endStr, out var end))
                {
                    intervals.Add(new OutageInterval(outageStart.Value, end));
                    outageStart = null;
                }
            }
        }

        if (outageStart.HasValue)
            intervals.Add(new OutageInterval(outageStart.Value, TimeOnly.MinValue));

        return intervals;
    }
}
