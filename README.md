# MusicWaffle.OfficialPlugins

The official plugins for [MusicWaffle](https://github.com/HardcoreMagazine/MusicWaffle), a free and open-source music player and library manager for Linux and Windows.

| Plugin | What it does | Permissions it asks for |
|---|---|---|
| [AutoTagger](AutoTagger/README.md) | Fills in the tags of your tracks from their file names and, if you allow it, from the web (MusicBrainz) | `network`: go online<br>`tracks.write`: change the tags, lyrics and pictures of your files |
| [LyricsFinder](LyricsFinder/README.md) | Finds lyrics for tracks that have none (LRCLIB, NetEase Cloud Music, lyrics.ovh) | `network`: go online<br>`tracks.read`: read the tags and lyrics of your files<br>`tracks.write`: change the tags, lyrics and pictures of your files<br>`playback.read`: see which track is playing |
| [CoverArtFinder](CoverArtFinder/README.md) | Finds the front cover of your tracks (Cover Art Archive) | `network`: go online<br>`tracks.read`: read the tags, lyrics and pictures of your files<br>`tracks.write`: change the tags, lyrics and pictures of your files |
| [RadioExporter](RadioExporter/README.md) | Exports the current radio buffer as an MP3 file | `radio.buffer`: see and copy the part of a radio station that the player holds in memory |

## For users

### Good to know

- A plugin is a small add-on that adds features to MusicWaffle. 
  It runs on your computer with the same rights as you, so install plugins only from authors you trust.
- Plugins are off by default. To turn one on, tick it in **Settings > Plugins**. The permissions it asks for are shown there.

### Install a plugin

1. Close MusicWaffle.
2. Copy the folder of the plugin (the one with `plugin.json` inside) into the plugins folder:

   | System | Plugins folder |
   |---|---|
   | Linux | `~/.config/MusicWaffle/Plugins` |
   | Windows | `%appdata%\MusicWaffle\Plugins` |

   Settings > Plugins has a button that opens this folder. 
   If you got the plugin as a zip, unzip it inside the plugins folder: you should get `Plugins/AutoTagger/plugin.json`.
3. Start MusicWaffle, open **Settings > Plugins**, read the permissions and tick the plugin.

MusicWaffle looks for plugins when it starts, so a plugin you add, remove or change is noticed after a restart.

### What goes online

| Plugin | When | What is sent | To |
|---|---|---|---|
| AutoTagger | Only when "Look up the other tags on the web" is on (it is on by default) | Artist and title of the track | musicbrainz.org |
| LyricsFinder | When you ask for lyrics, and by itself for the track that is playing when the automatic preview is on (it is on by default) | Artist and title of the track. LRCLIB may also get the album and the length | lrclib.net, music.163.com, api.lyrics.ovh |
| CoverArtFinder | When you ask for covers (the Auto-Tag menu or the button in the track editor) | Album artist and album of the track. Artist and title too when the track has no album or the album gives nothing | musicbrainz.org, coverartarchive.org (the pictures come from archive.org) |

No account and no key are needed. 
Nothing is sent to the authors of MusicWaffle. 
Like any web request, a request shows your IP address to the service. 
Every request also says who is asking: MusicWaffle, the plugin and the address of the MusicWaffle project page. 
Details are in the README of each plugin.

### Switch off or remove a plugin

- Untick it in Settings > Plugins. It stops at once, no restart needed.
- To remove it, close MusicWaffle and delete its folder from the plugins folder.
- What a plugin keeps (its settings, your own sources, the "no lyrics" marks) is in its data 
  folder: `~/.config/MusicWaffle/PluginData/<id>` on Linux, `%appdata%\MusicWaffle\PluginData\<id>` on Windows. 
  The `id` is `autotagger`, `lyricsfinder`, `coverartfinder` or `radioexporter`. Delete that folder as well if you want nothing left.

### Report a problem

Open an issue in this repository. 
Say which plugin it is about and what you did. 
The log files of MusicWaffle help most: see how to report a problem in the MusicWaffle repository.

## For developers

### Build

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
- The plugin API, `MusicWaffle.Plugins.dll`, is in the `lib` folder. 
  A plugin references it for compiling only, and does not ship it.
  To build for a newer MusicWaffle, replace it with the file from that version. 
  It is the same on every system.

In the folder of this repository:

```
dotnet build MusicWaffle.OfficialPlugins.slnx -c Release
```

The output folder of each plugin is the plugin folder: `<plugin>/bin/Release/net10.0` (the library, `plugin.json`, `Lang`, `Providers`).
For a folder with the name of the plugin, ready to zip (the folder itself at the top of the zip):

```
dotnet publish AutoTagger -c Release -o dist/AutoTagger
```

A Debug build generates a `.pdb` file: do NOT ship it.

The `Shared` folder holds source files that more than one plugin uses (for example `JsonPath`). 
Each plugin lists them in its project file and compiles them into its own library: there is no shared library, and a plugin folder holds only the files above.

The `PathMap` of the project files maps the repository folder instead of the project folder, because the files of `Shared` lie outside the project folder.
To use a plugin as a model for your own, copy the plugin folder and the `Shared` files it lists.

How to set up the project file, build and package a plugin is in chapter 4 of the [plugin guide](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/en/PLUGIN-GUIDE.md#4-project-setup-and-packaging).

Each plugin has its own README with a section for developers: how it works, the format of its source files and how to translate it.

### Writing your own plugin

The [plugin quick start](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/en/PLUGIN-QUICKSTART.md) and the [plugin guide](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/en/PLUGIN-GUIDE.md) are in the MusicWaffle repository. 
These plugins are examples of a settings page, menu items, buttons in the track editor, web requests and texts in several languages.

### Rules

- The code follows the rules of MusicWaffle: see [CONTRIBUTING.md](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/CONTRIBUTING.md).
- Changes made with AI tools: see [AGENTS.md](AGENTS.md).
- A change to what a plugin sends over the network (an address, a header, the data in a request) 
  also changes the privacy part of its README and the text of its settings page, in the same change.

## AI (LLMs) Disclaimer
AI was used to generate parts of the code. All changes were reviewed by at least 1 human. 

LLMs are great, but AI-generated code should never be blindly trusted\*\*.

\*\* - author's own opinion.

## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Note that **dependencies may have their own specific licensing requirements**
