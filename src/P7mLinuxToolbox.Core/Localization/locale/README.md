# Translating P7mLinuxToolbox

English and Italian ship compiled in the app (`.resx`). Any **further language** — or a
hot-fix to a shipped string — is a flat JSON file in a `locale/` folder next to the
application binary. It loads at runtime; no recompilation needed.

`en.json` in this folder is the reference: the full key set with the English values. Copy
it to start a new language.

## Adding a language

1. Copy `en.json` to `locale/<two-letter-code>.json` beside the deployed binary (e.g.
   `locale/fr.json` next to `P7mLinuxToolbox.Gui`), UTF-8 without BOM.
2. Translate the values. **Keys are stable identifiers: never rename, remove, or reorder
   them;** every key should be present (a missing key falls back to English for that string).
3. `{0}`, `{1}`, … are placeholders filled in by the app. Keep them all, in any order your
   language needs, and never translate the braces.
4. Validate with `python3 -m json.tool <code>.json` (invalid JSON is ignored and falls
   back to the compiled strings).
5. Restart the app: the new language appears in the Config language list next to English
   and Italian (the app discovers `locale/*.json` at startup).

## Trying it out

```bash
cp en.json <app-dir>/locale/fr.json
# translate, then restart the app
```

Note: a persisted choice whose JSON file was since removed falls back to English on the
next launch. To hot-fix a single English or Italian string, edit the deployed
`en.json` / add an `it.json` with just that key — it overrides the compiled value.
