# CoverArtFinder

Finds the front cover of your tracks on the web and puts it into the files.

## What it does

You select tracks and ask for their cover. 
CoverArtFinder looks the album up (by artist and album title), takes its front cover and writes it into the files. 
You can also do it for one track in the track editor, where you see the cover before you keep it.

It changes the front cover and nothing else: no tags, no lyrics, no other picture (back cover, booklet...).

## Install

1. Close MusicWaffle.
2. Copy the `CoverArtFinder` folder (the one with `plugin.json` inside) into the plugins folder:

| System | Plugins folder |
|---|---|
| Linux | `~/.config/MusicWaffle/Plugins` |
| Windows | `%appdata%\MusicWaffle\Plugins` |

3. Start MusicWaffle, open **Settings > Plugins**, and tick **CoverArtFinder**. Plugins are off by default.

The plugin asks for three permissions:

- **network**: to look covers up on the web.
- **tracks.read**: to see whether a track already has a front cover.
- **tracks.write**: to write the cover into your files. The permission also covers tags and lyrics, which this plugin never touches.

## Use

### Several tracks

1. Select one or more tracks.
2. Right-click, then **Auto-Tag > Cover art**.
3. A small message tells you what happened.

The tracks of one album share one search and one download. 
Expect about one second per album: MusicBrainz allows about one request per second, and CoverArtFinder keeps to that. 
The message appears at the end.

The menu item is shown only when at least one selected track has an artist and an album or a title.

A track that has a front cover is left alone, unless you switch on **Replace the covers tracks already have** in the settings.

### One track, in the editor

1. Open the track editor and go to the **Cover art** tab.
2. Click **Find cover**. The cover appears in the editor as the front cover.
3. Not the one you want? Click **Find cover** again for the next one. After the last one it starts over.
4. Click **Apply** to write it into the file, or **Cancel** to throw it away.

Nothing is written before you click Apply. 
The search uses the artist, album artist, album and title as they are in the editor now, so you can fix a tag first. 
The button works for a track that has a cover too: it replaces the front cover in the editor, and the file keeps its own until you click Apply. 
A cover that is the same picture as the one shown is not shown twice. 
When nothing is found the editor stays as it is; the log says why.

### The message at the end

| Line | Meaning |
|---|---|
| Covers written: 3 / 5 | 3 files got a front cover, out of 5 selected |
| Left alone (already has this or another cover) | The file has a front cover and replacing is off, or the cover found is the one the file has |
| Too few tags to search (needs an artist, and an album or a title) | Nothing to look for. They were left alone |
| No cover found | The web had nothing that looks like the album. The log names the file |
| Source did not answer | No network, or the source refused or was too busy |
| Cover not written | The file could not be read or written (read-only, in use, gone). The log has the reason |

The first line is always shown. The others are shown only when their number is not zero. 
Every line counts tracks, not albums.

If the web does not answer for 3 tracks in a row (no network, a time-out, or it is down or too busy), CoverArtFinder stops asking for the rest of the run. 
The tracks that were not looked up are counted in "Source did not answer".

## Read this before you run it

- **A cover it finds is written as the front cover of the file.** 
  With replacing on, it replaces the cover the file has. 
  It does not ask first and it cannot undo. 
  Try it on a few copies before you run it on your library.
- The covers on the web are uploaded by people. 
  The first one that looks like your album is taken, and it may be another edition of the album. 
  To see the picture before you keep it, use the button in the editor.
- A cover is not compared with the one the file has: a track either keeps its cover or gets a new one. 
- Only the front cover is changed. Other pictures, tags and lyrics are never touched.

## Settings

**Settings > Plugins > Cover art**

| Setting | What it does |
|---|---|
| Size of the cover | Small is about 500 pixels, large about 1200 (large by default). The exact size depends on the source. A larger cover makes the file bigger |
| Replace the covers tracks already have | Off by default: a track that has a front cover is skipped. This is for the Auto-Tag item. The button in the editor fills the editor, and you decide with Apply |
| Web sources | One switch per source. The sources are asked from the top, the first one that has a cover wins |

## How a cover is found

1. CoverArtFinder asks MusicBrainz for the albums called like the album of the track, by the album artist (the artist of the track when the album has none). 
   Brackets are left out of the search: "Abbey Road (Remastered)" is searched as "Abbey Road". 
2. The albums whose title and artist look alike (70% by default) are kept, the closest first. At most 5.
3. For each of them, the front cover comes from the Cover Art Archive: the large size, else 500 pixels, else 250 pixels. 
   The first one that exists wins. At most 3 albums are tried for one search.
4. A track without an album, or an album that gives nothing, is searched as a recording by title and artist. 
   The release that looks most like the album of the track is taken (else an official album that is neither a compilation nor a live one, the oldest first).

Only a picture that is a JPEG or a PNG is used. 
Wrong covers are worse than missing ones, so a doubtful album is rejected, not written.

Built-in source: [Cover Art Archive](https://coverartarchive.org), covers uploaded to the open music encyclopedia [MusicBrainz](https://musicbrainz.org).

## Privacy

- For every album (or track without an album), the plugin asks the sources that are switched on, from the top, until one has a cover. 
- The built-in source sends the **album artist** and the **album** to musicbrainz.org. 
  When the track has no album, or the album gives nothing, it sends the **artist** and the **title** too. 
  The length of the track is used on your computer to compare and is not sent.
- The Cover Art Archive (coverartarchive.org) gets the ID of the album that MusicBrainz named. The picture is sent from archive.org. 
- Like any web request, it shows your IP address to the services.
- Requests say who is asking (the `User-Agent`): 
  the name and version of MusicWaffle, the name of the plugin and the address of the MusicWaffle project page.
- No account, no key, no tracking. 
  The plugin sends requests only to the sources listed in its settings. 
  If you add a source of your own, it may receive the artist, album artist, album, and title of a track, depending on how that source is written.

## When something does not work

| Problem | What to check |
|---|---|
| No **Cover art** item in the Auto-Tag menu | None of the selected tracks has an artist and an album or a title, or the plugin is not ticked in Settings > Plugins |
| "No cover found" for an album you know exists | The log has a line "has no cover for" with the album. The tags may be spelled differently (fix them and try again), or the album has no cover in the Cover Art Archive |
| "Source did not answer" | No network, or the service is down or too busy. A "busy" answer (503 or 429) is tried again twice, after a short pause. After 3 tracks in a row without an answer, the rest of the run is not looked up. Try again later |
| The button in the editor does nothing | The log says why: too few tags, no cover found, or no more covers than the one shown |
| "Cover not written" | The file may be read-only or in use by another program |

For anything else, see how to report a problem in the MusicWaffle repository. 
Plugin errors are in the same logs. Say that the problem is with CoverArtFinder.

## For developers

### How a run works

1. `CoverMenu` adds the item to the `TrackAutoTag` menu slot. `CoverActions.CanRun` decides when it is visible. 
   `CoverEditorButton` adds "Find cover" to the `CoverArt` slot of the editor.
2. For every track, `CoverQuery.From` builds the query (null without an artist, or without an album and a title). 
   `CoverWriter.ReadFrontAsync` reads the pictures of the file: a front cover that is there ends the track (unless replacing is on).
3. `CoverFinder.FindAsync` asks the enabled sources in order of `quality`. 
   A source gives candidates (`ICoverProvider.FindAsync`) and the picture of a candidate (`ICoverProvider.DownloadAsync`). 
   At most 3 candidates are downloaded for one search; the first picture wins. 
   If no source has one, the track is counted as "no cover found" and a line goes to the log. 
   The result of a search is kept for the run (20 searches at most), so the tracks of one album share it. 
   When the sources could not be reached (no network, a time-out, a 429 or 5xx answer) for `SourceFailureLimit` (3) tracks in a row, 
   the rest of the run is not looked up: each of those tracks is counted as "source did not answer".
4. `CoverWriter.WriteFrontAsync` writes only `PictureType.Front` into `TrackChanges.Pictures`. A picture that is the one the file has is not written again.
5. `CoverRunSummary` is turned into the end message. Only one run works at a time: a click during a run is ignored.

The editor button calls `CoverFinder.FindNextAsync`: it remembers per track 
where it stopped (source, candidates, the next candidate, the hash of the last picture), 
so every click gives the next picture, round and round. A picture with the hash of the last one is skipped. 
The search is repeated when the candidates are used up. A call tries at most 3 downloads.

### The match score

Inside a source file, `match` tells how to pick results from the answer. `ResultChooser` scores every result:

- the similarity of the titles, the albums and the artists (0 to 1 each, for the ones `match` names), plus up to 0.1 for how close the length is;
- a result is rejected (no score) when the title, album or artist similarity is below `minTitle`, `minAlbum` or `minArtist` (0.7 each by default), 
  or the length differs by more than `durationTolerance`;
- the artist of the result is compared with the artist of the track and with the album artist: the closer one counts;
- the highest score comes first; results that score the same stay in the order of the answer.

`CandidateMatcher.Similarity` ignores brackets, accents, case and punctuation. 
Equal texts give 1. A text inside the other (the shorter one at least 3 characters and at least half as long) gives 0.85. 
Otherwise, it's `1 - editDistance / longerLength`.

When a recording is on several releases, `VariantChooser` picks the one that gives the cover: 
+100 when its title looks like the album tag of the track, +1 for every `prefer` condition it meets; a tie goes to the oldest date, then to the first.

The `quality` of a source does not enter any of this. It only orders the sources.

### Source files

A source is a JSON file. The files that come with the plugin are in `Providers/`. 
Your own go into `Providers` inside the data folder of the plugin (Settings > Plugins > Cover art shows the path):

| System | Data folder of the plugin |
|---|---|
| Linux | `~/.config/MusicWaffle/PluginData/coverartfinder` |
| Windows | `%appdata%\MusicWaffle\PluginData\coverartfinder` |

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
| `requestInterval` | Milliseconds to leave between two searches of this source, for all tracks and all runs. 0: no pause. Default 0. Set it when the source limits the requests: MusicBrainz asks for about one per second, so `coverartarchive.json` has 1100. The pictures are not kept apart by this |
| `headers` | Sent with every request. `User-Agent` replaces the default |
| `sizes` | What `{size}` stands for in an address: `small` and `large` (the two sizes the user can choose) to a text, for example `{ "small": "500", "large": "1200" }`. Both are needed when an address uses `{size}` |
| `variables` | Values for the web addresses, see below |
| `requests` | The searches, tried in order. The first one that gives candidates wins |

Variables. `artist`, `albumartist`, `title`, `album`, `duration` (seconds, empty when not known) 
and `query` (`albumartist - album`, or `artist - title` when the track has no album) exist without being listed. 
`artist` is the artist of the track, `albumartist` the artist of the album; each falls back to the other when it is empty. 
A variable you list replaces the one with the same name (`size` is taken). 
Each has a `type` (one of the six names) and `filters`.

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
| `url` | The address of the search. `{artist}`, `{albumartist}`, `{title}`, `{album}`, `{duration}`, `{query}`, `{size}` and your variables are filled in and encoded. `{name\|raw}` is not encoded. A `name=value` pair whose value is empty is left out |
| `headers` | Added to the headers of the source for this request |
| `needs` | Names of variables that must not be empty. The request is not sent for a track where one is empty (a search by album needs the album) |
| `candidates` | Path of the list of results in the answer. Empty: the answer is the list. Not set: the answer is the one result |
| `item` | Path inside a result to its data |
| `match` | How to pick results: `title`, `album`, `artist`, `duration` (paths), `durationDivisor`, `durationTolerance`, `minTitle`, `minAlbum`, `minArtist`. Not set: the results that pass `require` and `skip`, in the order of the answer |
| `require` | Conditions every result must meet: `path` and `is` or `isNot` |
| `skip` | Path of a flag. A result where it is true is not used |
| `fields` | Value name to path. The values can be used in `images` as `{name}`. A path with `*` gives all values joined with `, `. A name must not be a variable name |
| `filters` | Value name to a list of filters |
| `variants` | For an album on several releases (or a recording on several albums): `path`, `album`, `require`, `prefer`, `oldest`, `fields`. See `Providers/coverartarchive.json` |
| `images` | The addresses of the picture of a result, the best first: the first one that exists wins. `{size}`, the variables and the values of `fields` are filled in. An address that needs a value the result does not have is left out. At least one is needed |
| `label` | Path of a text (the album title) that names the cover in the log. Optional |

Paths look like `a.b.0.c`: names and list places, joined with dots. `*` stands for every element of a list.

An answer of 429 or 503 means "not now": the request is sent again after a pause, twice at most. 
The pause is the `Retry-After` of the answer (seconds; a date is not used) or 2 seconds when there is none. 
A source that asks for more than 10 seconds is not waited for: the request fails at once. 
Any other answer that is not a success (and not 404 or 410, which mean "not found") fails without another try. 
A picture that cannot be downloaded (too big, a server that is down) makes the next address of `images` the one to try.

### Add a source

An example for a made-up service. Save it as `example.json`:

```json
{
    "name": "Example Covers",
    "description": "Looks the album up by artist and title.",
    "quality": 60,
    "sizes": { "small": "300", "large": "1000" },
    "requests": [
        {
            "url": "https://api.example.org/albums?artist={albumartist}&title={album}",
            "needs": [ "album" ],
            "candidates": "albums",
            "match": { "album": "name", "artist": "artist.name" },
            "fields": { "id": "id" },
            "label": "name",
            "images": [ "https://img.example.org/c/{id}/{size}.jpg" ]
        }
    ]
}
```

It expects an answer like this:

```json
{ "albums": [ { "id": "42", "name": "Some Album", "artist": { "name": "Some Artist" } } ] }
```

and asks for `https://img.example.org/c/42/1000.jpg` (`300` when the user chose the small size). 
Put the file in your `Providers` folder, switch the plugin off and on, and the source appears in the settings.

A source that a file cannot describe is a class that implements `ICoverProvider`, added in `CoverArtFinderPlugin.InitializeAsync`.

### Texts and translations

The texts of the plugin are in `Lang/en.json`: flat `"Key": "value"` pairs. 
To translate, copy it to `Lang/<code>.json` (`de.json`, `de-DE.json`) and translate the values. 
The code is the language code of the application. A key missing from your file shows in English. 
The language changes while the application runs.

### Folder

```
CoverArtFinder/
├── plugin.json              description, permissions, entry library
├── CoverArtFinderPlugin.cs  the plugin class
├── Lang/                    texts
├── Providers/               shipped sources (coverartarchive.json)
├── Models/                  the shapes of the source files, queries and results
└── Services/                the work
```

The project also compiles the code of the `Shared` folder of the repository: `CandidateMatcher`, `ConditionChecker`, `ConditionConfig`, `JsonPath`, `PatternOptions`, `PluginTexts`, `RequestPacer`, `UrlTemplate`.

How to build and install a plugin, the permissions and the API are described in the [plugin guide](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/en/PLUGIN-GUIDE.md).

## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Note that **dependencies may have their own specific licensing requirements**
