using System.Text.Json;
using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Chooses, among the places a song is in (the releases of a recording), the one that gives the album and so the cover.
/// Only the variants that pass "require" are compared. The order of preference: a variant whose album looks like the album of the track,
/// then the one that passes more of "prefer", then the one with the smallest "oldest" date, then the first
/// </summary>
internal sealed class VariantChooser
{
    private const double AlbumMinSimilarity = 0.7;
    private const int AlbumWeight = 100;
    private const string NoDate = "9999-99-99";
    
    private readonly VariantConfig _config;
    
    /// <summary>
    /// Throws InvalidDataException when the configuration is wrong
    /// </summary>
    public VariantChooser(VariantConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.Path))
        {
            throw new InvalidDataException("'variants' needs a 'path'.");
        }
        
        ConditionChecker.Validate(config.Require, "variants.require");
        ConditionChecker.Validate(config.Prefer, "variants.prefer");
        _config = config;
    }
    
    /// <summary>
    /// The chosen variant, null when the result has none that passes "require"
    /// </summary>
    public JsonElement? Choose(JsonElement item, CoverQuery query)
    {
        JsonElement? best = null;
        var bestScore = -1;
        var bestDate = NoDate;
        foreach (var variant in GetVariants(item))
        {
            if (ConditionChecker.AreAllMet(variant, _config.Require))
            {
                var score = Score(variant, query);
                var date = _config.Oldest == null ? NoDate : JsonPath.GetText(variant, _config.Oldest) ?? NoDate;
                if (best == null || score > bestScore || (score == bestScore && string.CompareOrdinal(date, bestDate) < 0))
                {
                    best = variant;
                    bestScore = score;
                    bestDate = date;
                }
            }
        }
        
        return best;
    }
    
    private List<JsonElement> GetVariants(JsonElement item)
    {
        var variants = new List<JsonElement>();
        foreach (var element in JsonPath.Resolve(item, _config.Path))
        {
            if (element.ValueKind == JsonValueKind.Array)
            {
                variants.AddRange(element.EnumerateArray());
            }
            else
            {
                variants.Add(element);
            }
        }
        
        return variants;
    }
    
    private int Score(JsonElement variant, CoverQuery query)
    {
        var score = _config.Prefer.Count(x => ConditionChecker.IsMet(variant, x));
        if (_config.Album != null && query.Album.Length > 0
                                  && CandidateMatcher.BestSimilarity(query.Album, JsonPath.GetTexts(variant, _config.Album)) >= AlbumMinSimilarity)
        {
            score += AlbumWeight;
        }
        
        return score;
    }
}
