# RadioExporter

Exports the current radio buffer as an MP3 file.

## What it does

While a radio station plays, MusicWaffle keeps its last minutes in memory, so you can go back in them. 
The length is the setting **Online radio buffer (minutes)** (1 to 120). 
RadioExporter adds one item to the menu of the progress bar: **Save the buffer**. 
It writes everything the player holds, up to the moment of the click, into one MP3 file.

It saves nothing by itself, and it does not go online: it copies what the player already has.

## Install

1. Close MusicWaffle.
2. Copy the `RadioExporter` folder (the one with `plugin.json` inside) into the plugins folder:

| System | Plugins folder |
|---|---|
| Linux | `~/.config/MusicWaffle/Plugins` |
| Windows | `%appdata%\MusicWaffle\Plugins` |

3. Start MusicWaffle, open **Settings > Plugins**, and tick **RadioExporter**. Plugins are off by default.

The plugin asks for one permission:

- **radio.buffer**: to see how much of the station the player holds, and to copy it into a file.

## Use

1. Play a radio station.
2. Right-click the progress bar of the player.
3. Click **Save the buffer (12:40)**. The time is how much the player holds now.
4. A message tells you the name of the file, its length and its bitrate.

The item is shown only while a radio station is the active item. 
It is greyed out for the first second of a station and while a save is working. 
While a save works, the item shows how far it is (as of the moment the menu was opened).

The playback goes on while the file is written.

### What is in the file

- Everything the player held at the moment of the click, from the oldest part to the newest. 
  Where you are listening makes no difference: live, or minutes behind it.
- Nothing that came in after the click. For a newer file, click again.
- The beginning is not lost while the file is written: the player keeps it until the file is complete.
- A station that sends MP3 is copied as it came. 
  Any other station (AAC, Ogg, FLAC and so on) is encoded as MP3, at the bitrate it was sent with, rounded to one that MP3 has and then down to 320, 256, 192 or 128 kbps (224 gives 192; a station below 128 keeps the rounded value).
- Whatever the station sent: music, talk, news, adverts. The file is not cut into songs and no tags are written.

### The name of the file

`Title of the station`, a space, the date and time of the save, `.mp3`: `Groove Salad 2026-12-17 14-32-07.mp3`. 
The time is the time of your computer at the click.

- A station without a title is named after its address.
- Characters that Windows does not allow in a file name (`\ / : * ? " < > |` and control characters) become `_`. 
  This is done on every system, so the file can be copied from Linux to Windows.
- The title part is cut at 100 characters, or at 200 bytes when that comes first (some systems limit a name to 255 bytes). 
  The date and time are always kept.

While a file is written it has the name `<name>.mp3.part`. It gets its real name when it is complete. 
A save that fails or is cancelled leaves nothing behind.

## Read this before you use it

- **The file is the broadcast of the station.** 
  Whether you may keep or share it depends on the terms of the station and on the law where you live.
- The file can only be as long as the player's buffer: older sound is gone. 
  A longer buffer (the setting in MusicWaffle) means a longer file, and more memory used while a station plays.
- A station that is not MP3 is encoded again, so the sound is a little worse than the station's own.

## Settings

**Settings > Plugins > Radio buffer**

| Setting | What it does |
|---|---|
| Folder for the files | Where the files go. Press **Browse** to pick the folder, or write a full path. The folder is created when it does not exist. The default is the folder `MusicWaffle - Recordings` inside your OS 'Music' folder. Empty text box means the default path will be used. |

## Privacy

- Nothing goes online. The plugin makes no web request.
- It writes files into the folder of the settings, and nothing else. 
- No account, no key, no tracking.

## When something does not work

| Problem | What to check |
|---|---|
| No **Save the buffer** item in the menu of the progress bar | The active item is not a radio station, or the plugin is not ticked in Settings > Plugins |
| The item is greyed out | The player holds less than a second of the station (it just started), or a save is working |
| "Nothing to save" | The station was stopped right after the click, or the player holds less than a second of it |
| "The folder in the settings is not a full path" | Write the folder in full, for example `C:\Music\Radio` or `/home/you/Music/Radio` |
| "The buffer was not saved: ..." | The reason follows the message (no space left, no right to write, the folder is not usable). The log has the details |
| A file ending in `.part` in the folder | A save was cut off (MusicWaffle was closed, or the disk was full). Delete the file |

For anything else, see how to report a problem in the MusicWaffle repository. 
Plugin errors are in the same logs. Say that the problem is with RadioExporter.

## For developers

### How a save works

1. The menu item (`RadioMenu`) hands the active station to `RadioSaver`.
2. `ClipFileName` makes the name, `RadioSaver` opens `<name>.mp3.part` in the folder of the settings.
3. `Radio.GetClipAsync` is called with far more seconds than any buffer can hold. 
   The application takes everything it holds at that moment, keeps it from being dropped until the call ends, and writes it to the file while the playback goes on.
4. The file gets its real name. A message shows the result.

### Texts and translations

The texts of the plugin are in `Lang/en.json`: flat `"Key": "value"` pairs. 
To translate, copy it to `Lang/<code>.json` (`de.json`, `de-DE.json`) and translate the values. 
The code is the language code of the application. A key missing from your file shows in English. 
The language changes while the application runs.

### Folder

```
RadioExporter/
├── plugin.json              description, permissions, entry library
├── RadioExporterPlugin.cs   the plugin class
├── Lang/                    texts
└── Services/                the work
```

The project also compiles `PluginTexts` of the `Shared` folder of the repository.

How to build and install a plugin, the permissions and the API are described in the [plugin guide](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/en/PLUGIN-GUIDE.md).

## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)
