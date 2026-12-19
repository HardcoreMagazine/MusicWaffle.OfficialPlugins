# LyricsFinder

Finds lyrics for tracks that have none, on the web.

## What it does

When a track has no lyrics, LyricsFinder looks for them in three open services (LRCLIB, NetEase Cloud Music, lyrics.ovh) 
and shows them in the lyrics pane. You decide whether they go into the file.

- It writes **plain text lyrics only**. 
  When a service has lyrics with timing (synced), the plugin keeps the text and drops the timestamps, because the timing is often wrong.
- It leaves out the section tags that some services put into lyrics (lines that are only a tag in square brackets, like `[Verse 1]` or `[Chorus]`). 
  This can be switched off in the settings.
- It never replaces lyrics that a file already has.

## Install

1. Close MusicWaffle.
2. Copy the `LyricsFinder` folder (the one with `plugin.json` inside) into the plugins folder:

| System | Plugins folder |
|---|---|
| Linux | `~/.config/MusicWaffle/Plugins` |
| Windows | `%appdata%\MusicWaffle\Plugins` |

3. Start MusicWaffle, open **Settings > Plugins**, and tick **LyricsFinder**. Plugins are off by default.

The plugin asks for four permissions:

- **network**: to search the services.
- **playback.read**: to see which track is playing, for the automatic preview.
- **tracks.read**: to see whether a file has lyrics, and to show the preview in the lyrics pane.
- **tracks.write**: to write lyrics into a file, when you ask for it.

## Use

There are four ways to get lyrics. 
None of them shows a window: when nothing is found, or the search fails, nothing happens on screen. 
The reason is in the application log file.

### 1. The automatic preview

When a track without lyrics has played for two seconds, the plugin searches and shows what it found in the "lyrics" pane. 
**Nothing is written into the file.** The text is a suggestion.

It is on by default. A track you marked as having no lyrics (see below) is left alone.

### 2. The menu of the lyrics pane

Right-click the lyrics. The items depend on the track:

| Item | When | What it does |
|---|---|---|
| Source: ... | Lyrics are shown | A label: where the lyrics come from (the file, or the name of the service) |
| Find lyrics | No lyrics in the file, not marked, nothing shown | Searches and writes what it found into the file |
| Embed into file | No lyrics in the file, a preview is shown | Writes the preview into the file |
| Next provider | A preview is shown | Shows the lyrics of the next service. The services go round, so you can come back to the first |
| Mark as having no lyrics | No lyrics in the file, not marked yet | The automatic preview stops looking for this track (an instrumental, say) |
| Delete lyrics and retry search | The file has lyrics, or the track is marked | **Removes the lyrics from the file right away**, takes the mark away, searches again from the first service and shows the result as a preview |

"Delete lyrics and retry search" deletes first. If the search then finds nothing, the old lyrics are gone.

### 3. For many tracks at once

Select tracks, right-click, then **Auto-Tag > Lyrics**. 
For every track that has no lyrics, the plugin searches and **writes the lyrics into the file** at once, without a preview and without asking. 
With several tracks selected, tracks that have lyrics or are marked as having none are skipped. 
A track that fails does not stop the others.

### 4. In the track editor

On the **Lyrics** tab:

- **Find lyrics** fills the lyrics box with what it found. 
  Nothing is written until you press Apply. 
  It does nothing when the box already has text.
- **Mark as having no lyrics** is applied when you apply the track.

### What counts as "has no lyrics"

The file decides. A file has lyrics when it holds plain or synced lyrics. A preview is not part of the file.

A mark ends by itself when lyrics get into the file, whoever wrote them.

## Settings

**Settings > Plugins > Lyrics**

| Setting | What it does |
|---|---|
| Show lyrics of the playing track when it has none | On by default. Off: no automatic search |
| Remove section tags from found lyrics | On by default. Lines that are only a tag in square brackets (`[Verse 1]`, `[Chorus]`, `[Bridge: Artist]`) are left out of the lyrics the services give. Applies to lyrics found after the change. Lyrics that a file already has are not touched |
| Sources | One switch per service. The services are asked from the top, the first one that has lyrics wins |

## What it searches with

The plugin searches with the **Title** and **Artist** tags of the track (the Album artist, when the Artist tag is empty), 
plus the album and the length. It never uses the file name. A track without a title or an artist is not searched for.

If your tracks have only file names, run **AutoTagger** first.

When a service answers with several songs, the plugin takes the one whose title 
and artist look like those of the track and whose length is close (within 5 seconds by default). 
A doubtful result is rejected.

## Sources

| Source | Quality |
|---|---|
| LRCLIB | 90 |
| NetEase Cloud Music | 70 |
| lyrics.ovh | 50 |

The service with the higher quality is asked first. The search stops at the first service that has lyrics.

## Privacy

- **Automatic preview on (the default):** the plugin searches by itself, every time a track without lyrics plays for two seconds. 
  Nothing is asked of you. To stop it, switch the setting off.
- **What is sent:** to each service that is asked, the artist and the title of the track. 
  LRCLIB may also receive the album and the length (when its first search finds nothing). 
  NetEase and lyrics.ovh do not receive them. 
  The services are asked one after another and the search stops at the first one that has lyrics.
- Like any web request, it shows your IP address to the service.
- Requests say who is asking (the `User-Agent`): the name and version of MusicWaffle, 
  the name of the plugin and the address of the MusicWaffle project page.
- No account, no key, no tracking. The plugin sends requests only to the sources listed in its settings. 
  If you add a source of your own, it may receive the artist, title, album and length of a track, depending on how that source is written.
- The marks "has no lyrics" are kept in a file on your computer (`no-lyrics.json` in the data folder of the plugin).

| Service | Address |
|---|---|
| LRCLIB | `lrclib.net` |
| NetEase Cloud Music | `music.163.com` |
| lyrics.ovh | `api.lyrics.ovh` |

## When something does not work

| Problem | What to check |
|---|---|
| Nothing appears for a track | The track needs a title and an artist tag. The services may not have the lyrics. The track may be marked as having no lyrics. The log has the reason |
| No **Lyrics** item in the Auto-Tag menu | The track already has lyrics |
| **Find lyrics** is missing in the pane menu | The track has lyrics, is marked, or a preview is shown (use Embed into file) |
| A lyrics text looks wrong | Use **Next provider** to see the text of another service |

For anything else, see how to report a problem in the MusicWaffle repository. Plugin errors are in the same logs. Say that the problem is with LyricsFinder.

## For developers

### How it works

- `LyricsPlugin` creates the services and registers the menus, the editor controls and the settings page.
- `LyricsQuery.From` builds the query from the tags (null without a title or an artist).
- `LyricsFinder` asks the sources that are switched on in order of `quality`. 
  The first one that gives lyrics wins. `FindNextAsync` goes on from the source that gave the preview (the sources go round).
- `LyricsResult` holds plain text only. Synced lyrics from a source are turned into plain text by `LyricsText.StripTimestamps`.
- `LyricsWriter` writes `UnsyncedLyrics` only, and only after it has read the file again 
  and found no lyrics in it. `ClearAsync` removes plain and synced lyrics.
- `LyricsAutoPreview` listens to `ActiveItemChanged`, waits 2 seconds, 
  searches and hands the result to `LyricsPreview`. Skipping through tracks does not ask the servers for each one.
- `LyricsMarks` keeps the "no lyrics" marks in `no-lyrics.json` of the data folder. `LyricsMarkCleaner` takes a mark away when the file gets lyrics.
- One action runs at a time: a click during another action is ignored. Nothing is ever shown in a window.

### Source files

A source is a JSON file. The files that come with the plugin are in `Providers/`. 
Your own go into `Providers` inside the data folder of the plugin (Settings > Plugins > Lyrics shows the path):

| System | Data folder of the plugin |
|---|---|
| Linux | `~/.config/MusicWaffle/PluginData/lyricsfinder` |
| Windows | `%appdata%\MusicWaffle\PluginData\lyricsfinder` |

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
| `headers` | Sent with every request. `User-Agent` replaces the default |
| `variables` | Values for the web addresses: each has a `type` (`artist`, `title`, `album`, `duration`, `query`) and `filters` |
| `lookup` | A search that finds the song first, for sources that need an id. One request or a list of requests, tried in order. Its `take` values become variables for `requests`. Nothing found: the source has no lyrics |
| `requests` | The requests that give the lyrics, tried in order. The first one that gives lyrics wins |

`artist`, `title`, `album`, `duration` (seconds, empty when not known) and `query` (`artist - title`) exist as variables without being listed.

Request:

| Name | Meaning |
|---|---|
| `url` | The address. `{artist}`, `{title}`, `{album}`, `{duration}`, `{query}` and your variables are filled in and encoded. `{name\|raw}` is not encoded. A `name=value` pair whose value is empty is left out |
| `format` | `json` (default) or `html` |
| `headers` | Added to the headers of the source for this request |
| `filters` | Applied to every text the request found, one after another |
| `validations` | A text has to pass these to be lyrics: `["contains", text]`, `["not contains", text]`, `["matches", regex, options]`, `["not matches", regex, options]` (the options are the letters of the `regex` filter below) |
| `minLength` | A text with fewer characters is not lyrics |

For `json`:

| Name | Meaning |
|---|---|
| `candidates` | Path of the list of results. Empty: the answer is the list. Not set: the answer is the one result |
| `item` | Path inside a result to the data of the song |
| `match` | How to pick a result: `title`, `artist`, `duration` (paths), `durationDivisor`, `durationTolerance` (default 5), `minTitle`, `minArtist` (0.7). Not set: the first result that passes `require` and `skip` |
| `require` | Conditions every result must meet: `path` and `is` or `isNot` |
| `skip` | Path of a flag. A result where it is true is not used (an instrumental track) |
| `plain` | Path of the plain lyrics |
| `synced` | Path of synced (LRC) lyrics. Used when there is no plain text: the timestamps are cut off |
| `take` | For a `lookup`: variable name to path of its value |

A `json` request in `requests` needs `plain` or `synced`. A request in `lookup` is `json` and needs `take`, 
which only a `lookup` may have. Every entry of a `lookup` list has to take the same values.

For `html`: `extract` is a list of ways to find the lyrics in the page, tried in order. 
Each has either an `element` (`"div[data-lyrics-container=true]"`: a tag name 
and one attribute test `[name]`, `[name=value]`, `[name*=part]`, `[name^=start]`, `[name$=end]`) 
or a `pattern` (a regular expression with a group named `lyrics`), plus `exclude`, `options` (the letters of the `regex` filter below), `all` and `filters`. 
An `html` request has `extract` and none of `plain`, `synced`, `candidates`.

Filters change a text, one after another. A filter is a name (`"lowercase"`) or a list with its arguments (`["replace", "&", "and"]`):

| Filter | What it does |
|---|---|
| `lowercase`, `uppercase`, `trim` | As the names say |
| `["replace", from, to]` | Replaces a text |
| `["regex", pattern, replacement, options]` | Replaces by a regular expression. Options (optional), as letters: `i` ignore case, `s` a dot matches a line end, `m` multiline, `x` ignore white space in the pattern, `e` only named groups capture, `d` right to left, `l` culture invariant, `j` ECMAScript. Any other letter does nothing |
| `["before", text, ...]` | Keeps what is in front of the first of the texts |
| `strip accents`, `strip brackets` | Removes accents, or text in brackets |
| `strip html`, `decode html` | Removes tags, or decodes `&amp;` and the like |
| `unescape` | Turns backslash escapes of a script text into characters |
| `collapse lines` | No more than one empty line in a row |

Paths look like `a.b.0.c`: names and list places, joined with dots. `*` stands for every element of a list.

### Add a source

An example for a made-up service. Save it as `example.json`:

```json
{
    "name": "Example Lyrics",
    "description": "Searches by artist and title.",
    "quality": 60,
    "requests": [
        {
            "url": "https://api.example.org/lyrics/search?q={query}",
            "candidates": "",
            "match": { "title": "title", "artist": "artist", "duration": "length", "durationTolerance": 5 },
            "plain": "text",
            "synced": "lrc",
            "skip": "instrumental"
        }
    ]
}
```

It expects an answer like this:

```json
[ { "title": "Some Song", "artist": "Some Artist", "length": 201,
    "text": null, "lrc": "[00:01.00] first line\n[00:05.50] second line", "instrumental": false } ]
```

and gives the lyrics `first line` and `second line` (no timestamps). 
Put the file in your `Providers` folder, switch the plugin off and on, and the source appears in the settings.

Look at `Providers/lrclib.json` (several requests), `Providers/netease.json` (a `lookup` and a request that uses its `take` value) 
and `Providers/lyrics-ovh.json` (filters) for more.

A source that a file cannot describe is a class that implements `ILyricsProvider`, added in `LyricsPlugin.InitializeAsync`.

### Texts and translations

The texts of the plugin are in `Lang/en.json`: flat `"Key": "value"` pairs. 
To translate, copy it to `Lang/<code>.json` (`de.json`, `de-DE.json`) and translate the values. 
The code is the language code of the application. A key missing from your file shows in English. 
The language changes while the application runs.

### Folder

```
LyricsFinder/
├── plugin.json         description, permissions, entry library
├── LyricsPlugin.cs     the plugin class
├── Lang/               texts
├── Providers/          shipped sources (lrclib, netease, lyrics-ovh)
├── Models/             the shapes of the source files, queries and results
└── Services/           the work
```

The project also compiles the code of the `Shared` folder of the repository: `CandidateMatcher`, `ConditionConfig`, `JsonPath`, `PatternOptions`, `PluginTexts`, `UrlTemplate`.

How to build and install a plugin, the permissions and the API are described in the [plugin guide](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/en/PLUGIN-GUIDE.md).

## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Note that **dependencies may have their own specific licensing requirements**
