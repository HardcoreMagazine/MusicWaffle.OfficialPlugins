# AutoTagger

Fills in the tags of your tracks (artist, title, album and so on) from their file names and, if you allow it, from the web.

## What it does

For example, you have a file called `07 - Some Artist - Some Song.flac` and has no tags. 
AutoTagger reads the name and writes: track number 7, artist "Some Artist", title "Some Song". 
With the web option on, it also asks the web for the rest (album, album artist, number of tracks, year) and writes that too.

It never touches cover art or lyrics.

## Install

1. Close MusicWaffle.
2. Copy the `AutoTagger` folder (the one with `plugin.json` inside) into the plugins folder:

| System | Plugins folder |
|---|---|
| Linux | `~/.config/MusicWaffle/Plugins` |
| Windows | `%appdata%\MusicWaffle\Plugins` |

3. Start MusicWaffle, open **Settings > Plugins**, and tick **AutoTagger**. Plugins are off by default.

The plugin asks for two permissions:

- **network**: to look tags up on the web. It is not used when the web option is off.
- **tracks.write**: to write tags into your files. The permission also covers lyrics and pictures, which this plugin never touches.

## Use

1. Select one or more tracks.
2. Right-click, then **Auto-Tag > Tags from file name**.
3. A small message tells you what happened.

With the web option on, expect about one second per track: MusicBrainz allows about one request per second, and AutoTagger keeps to that. 
100 tracks take about two minutes. The message appears at the end.

The menu item is shown only when the name of at least one selected file fits a template (see below).

### The message at the end

| Line | Meaning |
|---|---|
| Tracks updated: 3 / 5 | 3 files were written, out of 5 selected. A file that already had the tags is not written and not counted |
| File name fits no template | The name of these files could not be read. They were left alone |
| Not found on the web | The web had nothing that looks like the track. The tags from the file name were still written. The log names the file |
| Web source did not answer | No network, or the web source refused or was too busy. The tags from the file name were still written |
| Tags not written | The file could not be written (read-only, in use, gone). The log has the reason |

The first line is always shown. The others are shown only when their number is not zero.

If the web source does not answer for 3 tracks in a row (no network / time-out, or it is down or too busy), 
AutoTagger stops asking it for the rest of the run. 
The tags from the file names are still written. The tracks that were not looked up are counted in "Web source did not answer".

## Read this before you run it

- **Every tag it finds replaces the tag in the file.** 
  It does not ask first and it cannot undo. 
  Try it on a few copies before you run it on your library.
- A tag it did not find is left as it is. It never empties a tag.
- A tag that already has the same value is not written again. A file that would not change is not written at all.
- The file name wins over the web: what the name says is written as it is, the web only fills in what the name does not say.
- Cover art and lyrics are never changed.

## Settings

**Settings > Plugins > Auto tagger**

| Setting | What it does |
|---|---|
| Look up the other tags on the web | On by default. Off: nothing is sent anywhere, only the file name is used |
| Custom template 1, 2, 3 | Your own ways to read a file name. Tried before the built-in ones, in this order. An empty box is ignored |
| Web sources | One switch per source. The sources are asked from the top, the first one that knows the track wins |

## File name templates

The extension (`.mp3`, `.flac`) is not part of the name. 
The name is read with your templates first, then with the built-in ones, from the top. 
The first template that fits wins.

### Built-in templates

| Template | Reads a name like | As |
|---|---|---|
| `%number% - %artist% - %title%` | `03 - Some Artist - Some Song` | number 3, artist, title |
| `%number%. %artist% - %title%` | `03. Some Artist - Some Song` | number 3, artist, title |
| `%number% - %title%` | `03 - Some Song` | number 3, title |
| `%number%. %title%` | `03. Some Song` | number 3, title |
| `%artist% - %title%` | `Some Artist - Some Song` | artist, title |

A name like `Some Song` fits none of them and is left alone, unless you add a template of your own.

### Your own templates

Names you can use:

| Name | What it matches |
|---|---|
| `%artist%` | Text |
| `%title%` | Text |
| `%album%` | Text |
| `%albumartist%` | Text |
| `%number%` | The track number: 1 to 3 digits. 0 is ignored |
| `%year%` | A year: 4 digits |

Rules:

- Each name can be used once in a template.
- Two names need some text between them, for example ` - `. `%artist%%title%` is not allowed.
- Capital and small letters do not matter. A run of spaces counts as one space.
- A template that is not valid is skipped, and the log says why.

Examples:

| Template | Reads a name like | As |
|---|---|---|
| `%title% - %artist%` | `Some Song - Some Artist` | title, artist |
| `%number%. %title% - %artist%` | `03. Some Song - Some Artist` | number 3, title, artist |
| `%artist% - %title% (%year%)` | `Some Artist - Some Song (1999)` | artist, title, year 1999 |
| `%artist% - %album% - %number% - %title%` | `Some Artist - Some Album - 03 - Some Song` | artist, album, number 3, title |
| `%title%` | `Some Song` | title only |

Your templates are tried first. That is why `%title% - %artist%` works: 
without it, the built-in `%artist% - %title%` would read `Some Song - Some Artist` the other way round, with "Some Song" as the artist.

A template with only `%title%` is for files that already have an artist tag: 
the web search then uses the artist from the tags.

## How the web result is chosen

AutoTagger searches by title and artist. The web may answer with several tracks, 
and it takes the one that looks most like yours: the title 
and the artist have to look alike (70% by default), and the length has to be close. 
If nothing is similar enough, nothing is written from the web, 
and you see "Not found on the web" (the log names the file). 
Wrong tags are worse than missing tags, so a doubtful result is rejected, not written.

How alike the result looked is not shown anywhere. You only see the outcome.

The title and artist are taken from the file name; if the name does not have them, 
from the tags the file already has. A track with no title or no artist anywhere is not looked up.

Built-in source: [MusicBrainz](https://musicbrainz.org), an open music encyclopedia.

## Privacy

- **Web option off:** nothing leaves your computer.
- **Web option on:** for every track, the plugin asks the sources that are switched on, from the top, until one has an answer. 
  The built-in source, MusicBrainz, receives the **artist and title** of the track. 
  The length of the track is used on your computer to compare and is not sent.
- Like any web request, it shows your IP address to the service.
- Requests say who is asking (the `User-Agent`): the name and version of MusicWaffle, the name of the plugin and the address of the MusicWaffle project page.
- No account, no key, no tracking. 
  The plugin sends requests only to the sources listed in its settings. 
  If you add a source of your own, it may receive the artist, title, album and length of a track, depending on how that source is written.

## When something does not work

| Problem | What to check |
|---|---|
| No **Tags from file name** item in the menu | None of the selected file names fits a template, or the plugin is not ticked in Settings > Plugins |
| "Not found on the web" for a track you know exists | The log has a line "No web source has tags for" with the file. The name or the tags may be spelled differently. Fix the spelling or add a template that reads the name better |
| "Web source did not answer" | No network, or the service is down or too busy. A "busy" answer (503 or 429) is tried again twice, after a short pause. After 3 tracks in a row without an answer, the rest of the run is not looked up. Try again later |
| "Tags not written" | The file may be read-only or in use by another program |

For anything else, see how to report a problem in the MusicWaffle repository. 
Plugin errors are in the same logs. Say that the problem is with AutoTagger.

## For developers

### How a run works

1. `AutoTagMenu` adds the item to the `TrackAutoTag` menu slot. `AutoTagActions.CanRun` decides when it is visible.
2. For every track, `NameParser` reads `Path.GetFileNameWithoutExtension(track.Location)`: the user's templates first, then the built-in ones. 
   No match: the track is counted as "no template" and nothing else happens to it.
3. With the web option on, `TagQuery.From` builds the query (null without a title or an artist) 
   and `TagFinder` asks the enabled sources in order of `quality`. The requests to one source are kept `requestInterval` apart, 
   and a 429 or 503 answer is tried again (see below). The first source that has tags for the track wins. 
   If none has, the track is counted as "not found on the web" and a line goes to the log.
   When the sources could not be reached (no network, a time-out, a 429 or 5xx answer) for `WebFailureLimit` (3) tracks in a row, 
   the rest of the run is not looked up: each of those tracks is counted as "web source did not answer" and the tags of the name are still written. 
4. `TagValues.Merge`: the name wins, the web fills the rest.
5. `TagWriter` writes only the tags that differ from what the file has. 
   Blank values are never written. Pictures and lyrics are never in `TrackChanges`.
6. `TagRunSummary` is turned into the end message. Only one run works at a time: a click during a run is ignored.

### The match score

Inside a source file, `match` tells how to pick one track from the answer. `ResultChooser` scores every candidate:

- the similarity of the titles (0 to 1) plus the similarity of the artists (0 to 1), plus up to 0.1 for how close the length is;
- a candidate is rejected (no score) when the title similarity is below `minTitle`, 
  the artist similarity is below `minArtist` (0.7 each by default), or the length differs by more than `durationTolerance`;
- the highest score wins.

`CandidateMatcher.Similarity` ignores brackets, accents, case and punctuation. 
Equal texts give 1. A text inside the other (the shorter one at least 3 characters and at least half as long) gives 0.85. 
Otherwise, it's `1 - editDistance / longerLength`.

When a recording is on several releases, `VariantChooser` picks the one 
that gives the album: +100 when its title looks like the album tag of the track, 
+1 for every `prefer` condition it meets; a tie goes to the oldest date, then to the first.

The `quality` of a source does not enter any of this. It only orders the sources.

The score stays inside the plugin. It is not logged and not shown.

### Source files

A source is a JSON file. The files that come with the plugin are in `Providers/`. 
Your own go into `Providers` inside the data folder of the plugin (Settings > Plugins > Auto tagger shows the path):

| System | Data folder of the plugin |
|---|---|
| Linux | `~/.config/MusicWaffle/PluginData/autotagger` |
| Windows | `%appdata%\MusicWaffle\PluginData\autotagger` |

- The file name without `.json` is the ID of the source. The switch in the settings is stored as `provider.<ID>`.
- A file in your folder with the same name as a shipped file replaces it.
- Sources are loaded when the plugin starts: switch the plugin off and on after a change.
- A file that cannot be read is written to the log and left out. The others still load.
- Names are NOT case-sensitive. Comments and trailing commas are allowed. A name the plugin does not know is an error.

Source:

| Name | Meaning |
|---|---|
| `name` | Shown in the settings |
| `description` | Shown under the name (optional) |
| `quality` | Sources with a higher number are asked first. Default 50 |
| `enabled` | `false`: off until the user switches it on. Default `true` |
| `requestInterval` | Milliseconds to leave between two requests to this source, for all tracks and all runs. 0: no pause. Default 0. Set it when the source limits the requests: MusicBrainz asks for about one per second, so `musicbrainz.json` has 1100 |
| `headers` | Sent with every request. `User-Agent` replaces the default |
| `variables` | Values for the web addresses, see below |
| `requests` | The requests, tried in order. The first one that gives tags wins |

Variables. `artist`, `title`, `album`, `duration` (seconds, empty when not known) 
and `query` (`artist - title`) exist without being listed. A variable you list replaces the one with the same name. 
Each has a `type` (one of those five) and `filters`.

Filters change a text, one after another. A filter is a name (`"lowercase"`) or a list with its arguments (`["replace", "&", "and"]`):

| Filter | What it does |
|---|---|
| `lowercase`, `uppercase`, `trim` | As the names say |
| `["replace", from, to]` | Replaces a text |
| `["regex", pattern, replacement, options]` | Replaces by a regular expression. Options (optional), as letters: `i` ignore case, `s` a dot matches a line end, `m` multiline, `x` ignore white space in the pattern, `e` only named groups capture, `d` right to left, `l` culture invariant, `j` ECMAScript. Any other letter does nothing |
| `["before", text, ...]` | Keeps what is in front of the first of the texts |
| `strip accents`, `strip brackets`, `decode html` | As the names say |

Request:

| Name | Meaning |
|---|---|
| `url` | The address. `{artist}`, `{title}`, `{album}`, `{duration}`, `{query}` and your variables are filled in and encoded. `{name\|raw}` is not encoded. A `name=value` pair whose value is empty is left out |
| `headers` | Added to the headers of the source for this request |
| `candidates` | Path of the list of results in the answer. Empty: the answer is the list. Not set: the answer is the one result |
| `item` | Path inside a result to the data of the song |
| `match` | How to pick a result: `title`, `artist`, `duration` (paths), `durationDivisor`, `durationTolerance`, `minTitle`, `minArtist`. Not set: the first result that passes `require` and `skip` |
| `require` | Conditions every result must meet: `path` and `is` or `isNot` |
| `skip` | Path of a flag. A result where it is true is not used |
| `fields` | Tag name to path. Names: `album`, `albumArtist`, `publisher`, `genre`, `number`, `numberOfTotal`, `year`. A path with `*` gives all values joined with `, ` |
| `filters` | Tag name to a list of filters |
| `variants` | For a song on several releases: `path`, `album`, `require`, `prefer`, `oldest`, `fields`. See `Providers/musicbrainz.json` |

Paths look like `a.b.0.c`: names and list places, joined with dots. `*` stands for every element of a list.

An answer of 429 or 503 means "not now": the request is sent again after a pause, twice at most. 
The pause is the `Retry-After` of the answer (seconds; a date is not used) or 2 seconds when there is none. 
A source that asks for more than 10 seconds is not waited for: the request fails at once. 
Any other answer that is not a success (and not 404 or 410, which mean "not found") fails without another try.

### Add a source

An example for a made-up service. Save it as `example.json`:

```json
{
    "name": "Example Music DB",
    "description": "Looks the track up by artist and title.",
    "quality": 60,
    "requests": [
        {
            "url": "https://api.example.org/tracks?artist={artist}&title={title}",
            "candidates": "results",
            "match": { "title": "name", "artist": "artist.name", "duration": "seconds", "durationTolerance": 8 },
            "fields": { "album": "album.title", "genre": "genre", "year": "released" },
            "filters": { "year": [ ["regex", "^(\\d{4}).*$", "$1"] ] }
        }
    ]
}
```

It expects an answer like this:

```json
{ "results": [ { "name": "Some Song", "artist": { "name": "Some Artist" }, "seconds": 201,
                 "album": { "title": "Some Album" }, "genre": "Rock", "released": "1999-05-04" } ] }
```

and gives album "Some Album", genre "Rock", year "1999". 
Put the file in your `Providers` folder, switch the plugin off and on, and the source appears in the settings.

A source that a file cannot describe is a class that implements `ITagProvider`, added in `AutoTaggerPlugin.InitializeAsync`.

### Texts and translations

The texts of the plugin are in `Lang/en.json`: flat `"Key": "value"` pairs. 
To translate, copy it to `Lang/<code>.json` (`de.json`, `de-DE.json`) and translate the values. 
The code is the language code of the application. A key missing from your file shows in English. 
The language changes while the application runs.

### Folder

```
AutoTagger/
├── plugin.json         description, permissions, entry library
├── AutoTaggerPlugin.cs the plugin class
├── Lang/               texts
├── Providers/          shipped sources (musicbrainz.json)
├── Models/             the shapes of the source files, queries and results
└── Services/           the work
```

The project also compiles the code of the `Shared` folder of the repository: `CandidateMatcher`, `ConditionChecker`, `ConditionConfig`, `JsonPath`, `PatternOptions`, `PluginTexts`, `RequestPacer`, `UrlTemplate`.

How to build and install a plugin, the permissions and the API are described in the [plugin guide](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/en/PLUGIN-GUIDE.md).

## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Note that **dependencies may have their own specific licensing requirements**
