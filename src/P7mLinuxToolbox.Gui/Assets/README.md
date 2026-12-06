# Branding assets

Original artwork created for P7mLinuxToolbox and released under the project MIT license.
No third-party logos, marks, or brand assets are included.

| File | Purpose |
| --- | --- |
| `app-icon.png` / `app-icon.ico` | Window icon and Windows executable icon (hand-drawn master: `app-icon.svg`). |
| `app-icon-dark.png` | Dark-badge variant for the dark-theme lockup (master: `app-icon-dark.svg`). |
| `app-icon.svg` / `app-icon-dark.svg` | Hand-drawn vector masters, light badge and dark badge. PNGs are rendered from these. |
| `app-icon.svg` | Vector master of the icon, auto-traced from the PNG (kept for future reference). |
| `logo-light.svg` | Vector master of the Light lockup, auto-traced from the PNG (kept for future reference). |
| `logo-dark.svg` | Vector master of the Dark lockup, auto-traced from the PNG (kept for future reference). |
| `logo-light.png` | Top-bar lockup for the Light theme (warm beige + red). |
| `logo-dark.png` | Top-bar lockup for the Dark theme (graphite + cyan). |
| `banner-light.png` | Home banner for the Light theme. |
| `banner-dark.png` | Home banner for the Dark theme. |

Mark concept: the historical P7m container name, a signature flourish, and a generic
notary-seal accent. The artwork is original and intentionally generic; third-party
company logos and brand assets are not included.

The SVG masters reference the Inter typeface (SIL Open Font License 1.1, same as
the embedded `Avalonia.Fonts.Inter` UI font — see `THIRD-PARTY-NOTICES.md`), with a
generic `sans-serif` fallback. No proprietary font (e.g. Segoe UI) is required or
embedded. The shipped PNG/ICO files are plain raster renders and contain no font
software; re-render them from the SVG masters when the artwork changes.

### Regenerating the raster assets

Requires the Inter font installed for fontconfig (any recent Inter release;
the UI embeds the same family via `Avalonia.Fonts.Inter`) and Python with
`cairosvg` + Pillow.

> **Grayscale antialiasing.** Render with subpixel (LCD) rendering disabled,
> otherwise the export bakes colored fringes into the text — very visible as
> red/green ghosts on the dark assets. Use a `fonts.conf` that includes the
> system config and sets `rgba` to `none`, and point fontconfig at it:

```bash
export FONTCONFIG_FILE=/tmp/opencode/render/fonts.conf
```

```xml
<?xml version="1.0"?>
<!DOCTYPE fontconfig SYSTEM "fonts.dtd">
<fontconfig>
  <include ignore_missing="no">/etc/fonts/fonts.conf</include>
  <match target="font">
    <edit name="rgba" mode="assign"><const>none</const></edit>
  </match>
</fontconfig>
```

```bash
python3 -m venv /tmp/opencode/render && /tmp/opencode/render/bin/pip install cairosvg pillow
```

1. Render the icons at 512×512 from the repo root
   (`Assets` = `src/P7mLinuxToolbox.Gui/Assets`):

   ```python
   import cairosvg
   for name in ("app-icon", "app-icon-dark"):
       cairosvg.svg2png(url=f"{Assets}/{name}.svg",
                        write_to=f"{Assets}/{name}.png",
                        output_width=512, output_height=512)
   ```

2. Render the logos at their native 659×140. The logo SVGs reference the
   icon PNGs relatively and some renderers do not fetch external files, so
   inline the icon as a base64 `data:` URI first (in memory — do not commit
   the inlined copy), then render.
3. Rebuild the Home banners: `python3 scripts/make-banners.py`.
4. Rebuild the Windows icon (16–256 px):
   `convert Assets/app-icon.png -define icon:auto-resize=256,128,64,48,32,24,16 Assets/app-icon.ico`.
