using System.Text.Json;
using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// The conditions of a provider file ("require", "prefer"): the value at a path is, or is not, a given one
/// </summary>
internal static class ConditionChecker
{
    /// <summary>
    /// Throws InvalidDataException for a condition that has neither "is" nor "isNot"
    /// </summary>
    /// <param name="where">Where the conditions are written: named in the error</param>
    public static void Validate(IEnumerable<ConditionConfig> conditions, string where)
    {
        foreach (var condition in conditions)
        {
            if (condition.Is == null && condition.IsNot == null)
            {
                throw new InvalidDataException($"A condition of '{where}' ('{condition.Path}') needs 'is' or 'isNot'.");
            }
        }
    }
    
    public static bool IsMet(JsonElement item, ConditionConfig condition)
    {
        var value = JsonPath.First(item, condition.Path);
        if (condition.Is != null && (value == null || !JsonPath.AreEqual(value.Value, condition.Is.Value)))
        {
            return false;
        }
        if (condition.IsNot != null && value != null && JsonPath.AreEqual(value.Value, condition.IsNot.Value))
        {
            return false;
        }
        
        return true;
    }
    
    public static bool AreAllMet(JsonElement item, IEnumerable<ConditionConfig> conditions)
    {
        return conditions.All(x => IsMet(item, x));
    }
}
