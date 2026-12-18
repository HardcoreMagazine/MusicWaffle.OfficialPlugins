# AI tools and agents

Contributions made with AI tools (LLMs, assistants, coding agents) are welcome.
They follow the same rules as any other contribution: the rules of MusicWaffle, in [CONTRIBUTING.md](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/CONTRIBUTING.md).
The tool does not change who is responsible: the person who submits the change is.

## For the person submitting

- You are the author. Review every line.
- You must understand and be able to defend everything you submit. If you cannot, do not submit it.
- You are responsible for correctness, security and licensing. Do not submit code that is not yours to submit, such as code a tool copied from a source with an incompatible license.
- Disclose meaningful tool use in the change description: the tool and model, which parts it produced, the prompt or a summary of it, and how you tested the result. Example trailer: `Assisted-by: <tool>:<model>`.
- No disclosure is needed for formatters, IDE refactoring, mechanical renames or short autocomplete.
- Maintainers may ask for more explanation, review the change more closely, or reject it. If in doubt, disclose.

## For the agent

- Read [CONTRIBUTING.md](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/CONTRIBUTING.md) before you change code. Follow it, including member order and the placement of nested methods.
- Read the [plugin guide](https://github.com/HardcoreMagazine/MusicWaffle/blob/HEAD/documentation/en/PLUGIN-GUIDE.md) before you use the plugin API. Never implement the interfaces of the API (`IPluginContext` and the like): only the application does.
- Do only what was asked. Do not restyle or restructure other code. A request to move code means moving it and nothing else.
- If code, data, a file or a requirement is missing, say so and ask. Do not guess and do not invent.
- Fixing a bug: reproduce it first. If you cannot, stop and report that.
- Never sign off, certify or claim anything in the person's name.
- Never push, publish or send anything yourself. Prepare the change and hand it to the person.
- Never report a build, test or run result you did not get. State what you could not compile, run or check.

### Plugin rules

- The `id` in `plugin.json` never changes. `entry` is the name of the plugin library and matches the name of the project.
- Ask for only the permissions the plugin uses. A new call that needs a permission changes `permissions` in `plugin.json` and the list of permissions in the README of the plugin.
- Text the user can see is never hard-coded. Add a key to `Lang/en.json` (flat `"Key": "value"` pairs, grouped by prefix) and read it through `PluginTexts`.
- The README of a plugin says what it sends over the network and to whom. A change of an address, a header or the data in a request changes that part of the README and the text of the settings page, in the same change.
- A new web source is a JSON file in `Providers/`. Its host goes into the privacy part of the README.
- No new NuGet packages without approval.

### Handing over

- Changed files only, at their repository paths.
- Files to delete, listed.
- New localization keys, listed.
- Changes to `plugin.json`, listed.
- What was not verified.
