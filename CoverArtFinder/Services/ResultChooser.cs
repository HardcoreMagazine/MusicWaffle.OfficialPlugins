using System.Text.Json;
using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Puts the results of a search that fit the track in order.
/// It takes the list of results ("candidates") and the data of each result ("item"), and drops what does not pass "require" and "skip".
/// With "match", the title, the album, the artist and the length have to be close; the closest comes first
/// (the title, the album and the artist count most, then the length).
/// Without "match" the results that are not dropped stay in the order of the answer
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
        if (match != null && (match.MinTitle is < 0 or > 1 || match.MinAlbum is < 0 or > 1 || match.MinArtist is < 0 or > 1
                              || match.DurationTolerance < 0 || match.DurationDivisor <= 0))
        {
            throw new InvalidDataException("'match' has a value out of range: minTitle, minAlbum and minArtist are 0-1, " +
                                           "durationTolerance is 0 or more, durationDivisor is more than 0.");
        }
        
        _config = config;
    }
    
    /// <summary>
    /// The data of the results that fit, the best first; empty when none fits. Results that score the same stay in the order of the answer
    /// </summary>
    public IReadOnlyList<JsonElement> Rank(JsonElement root, CoverQuery query)
    {
        var scored = new List<(JsonElement Item, double Score, int Order)>();
        foreach (var candidate in GetCandidates(root))
        {
            var item = _config.Item == null ? candidate : JsonPath.First(candidate, _config.Item);
            if (item != null && IsAllowed(item.Value))
            {
                var score = Score(item.Value, query);
                if (score != null)
                {
                    scored.Add((item.Value, score.Value, scored.Count));
                }
            }
        }
        
        return scored
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Order)
            .Select(x => x.Item)
            .ToList();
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
    private double? Score(JsonElement item, CoverQuery query)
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
        if (match.Album != null)
        {
            var similarity = CandidateMatcher.BestSimilarity(query.Album, JsonPath.GetTexts(item, match.Album));
            if (similarity < match.MinAlbum)
            {
                return null;
            }
            score += similarity;
        }
        if (match.Artist != null)
        {
            // a song of a guest is by the artist of the track, a compilation is by "Various Artists": the closer of the two counts
            var artists = JsonPath.GetTexts(item, match.Artist);
            var similarity = Math.Max(CandidateMatcher.BestSimilarity(query.Artist, artists), CandidateMatcher.BestSimilarity(query.AlbumArtist, artists));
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
