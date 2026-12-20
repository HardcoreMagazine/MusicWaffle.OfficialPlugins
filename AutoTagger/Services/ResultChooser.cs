using System.Text.Json;
using MusicWaffle.OfficialPlugins.AutoTagger.Models;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// Chooses the result of a search that fits the track.
/// It takes the list of results ("candidates") and the data of the song inside each one ("item"), and drops what does not pass "require" and "skip".
/// With "match", the title, the artist and the length of a result have to be close to the track's; the best one wins (title and artist count most, then the length).
/// Without "match" the first result that is not dropped wins
/// </summary>
internal sealed class ResultChooser
{
    private readonly RequestConfig _config;
    
    /// <summary>
    /// Throws InvalidDataException when the configuration is wrong
    /// </summary>
    public ResultChooser(RequestConfig config)
    {
        ConditionChecker.Validate(config.Require, "require");
        
        var match = config.Match;
        if (match != null && (match.MinTitle is < 0 or > 1 || match.MinArtist is < 0 or > 1 || match.DurationTolerance < 0 || match.DurationDivisor <= 0))
        {
            throw new InvalidDataException("'match' has a value out of range: minTitle and minArtist are 0-1, " +
                                           "durationTolerance is 0 or more, durationDivisor is more than 0.");
        }
        
        _config = config;
    }
    
    /// <summary>
    /// The data of the chosen song, null when no result fits
    /// </summary>
    public JsonElement? Choose(JsonElement root, TagQuery query)
    {
        JsonElement? best = null;
        var bestScore = -1.0;
        foreach (var candidate in GetCandidates(root))
        {
            var item = _config.Item == null ? candidate : JsonPath.First(candidate, _config.Item);
            if (item != null && IsAllowed(item.Value))
            {
                var score = Score(item.Value, query);
                if (score != null && score.Value > bestScore)
                {
                    best = item;
                    bestScore = score.Value;
                }
            }
        }
        
        return best;
    }
    
    private List<JsonElement> GetCandidates(JsonElement root)
    {
        var candidates = new List<JsonElement>();
        if (_config.Candidates == null)
        {
            candidates.Add(root);
        }
        else
        {
            foreach (var element in JsonPath.Resolve(root, _config.Candidates))
            {
                if (element.ValueKind == JsonValueKind.Array)
                {
                    candidates.AddRange(element.EnumerateArray());
                }
                else
                {
                    candidates.Add(element);
                }
            }
        }
        
        return candidates;
    }
    
    private bool IsAllowed(JsonElement item)
    {
        if (_config.Skip != null && JsonPath.First(item, _config.Skip) is { ValueKind: JsonValueKind.True })
        {
            return false;
        }
        
        return ConditionChecker.AreAllMet(item, _config.Require);
    }
    
    /// <summary>
    /// Null when the result is too different from the track, otherwise a score: the higher, the closer
    /// </summary>
    private double? Score(JsonElement item, TagQuery query)
    {
        var match = _config.Match;
        if (match == null)
        {
            return 0;
        }
        
        var score = 0.0;
        if (match.Title != null)
        {
            var similarity = CandidateMatcher.BestSimilarity(query.Title, JsonPath.GetTexts(item, match.Title));
            if (similarity < match.MinTitle)
            {
                return null;
            }
            score += similarity;
        }
        if (match.Artist != null)
        {
            var similarity = CandidateMatcher.BestSimilarity(query.Artist, JsonPath.GetTexts(item, match.Artist));
            if (similarity < match.MinArtist)
            {
                return null;
            }
            score += similarity;
        }
        if (match.Duration != null && query.Duration > 0)
        {
            var length = JsonPath.GetNumber(item, match.Duration);
            if (length != null)
            {
                var difference = Math.Abs(length.Value / match.DurationDivisor - query.Duration);
                if (difference > match.DurationTolerance)
                {
                    return null;
                }
                // a second more or less is noise: the length only decides between results that are alike
                score += 0.1 * (1 - difference / (match.DurationTolerance + 1));
            }
        }
        
        return score;
    }
}
