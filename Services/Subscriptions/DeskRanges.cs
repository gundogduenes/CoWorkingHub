using CoWorkingHub.Models;

namespace CoWorkingHub.Services.Subscriptions;

// Desks in a row are shown as one range ("Desk 201-210"), one list per zone
public static class DeskRanges
{
    public static List<string> Format(List<Space> desks)
    {
        var ranges = new List<string>();
        foreach (var zone in desks.GroupBy(d => d.Zone?.Name))
        {
            var names = zone.OrderBy(d => d.PositionIndex).ThenBy(d => d.Name).Select(d => d.Name).ToList();
            var start = 0;
            for (var i = 1; i <= names.Count; i++)
            {
                // Keep going while the next desk has the next number
                if (i < names.Count && IsNextDesk(names[i - 1], names[i]))
                {
                    continue;
                }

                var text = i - 1 == start ? names[start] : $"{names[start]}-{names[i - 1].Split(' ').Last()}";
                ranges.Add(zone.Key is null ? text : $"{zone.Key} · {text}");
                start = i;
            }
        }

        return ranges;
    }

    // "Desk 201" -> "Desk 202": same text before the number, number + 1
    private static bool IsNextDesk(string name, string nextName)
    {
        var space = name.LastIndexOf(' ');
        var nextSpace = nextName.LastIndexOf(' ');
        if (space < 0 || nextSpace < 0 || name[..space] != nextName[..nextSpace])
        {
            return false;
        }

        return int.TryParse(name[(space + 1)..], out var number)
            && int.TryParse(nextName[(nextSpace + 1)..], out var nextNumber)
            && nextNumber == number + 1;
    }
}
