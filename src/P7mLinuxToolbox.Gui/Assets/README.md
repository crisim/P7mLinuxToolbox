# Branding assets

Original artwork created for P7mLinuxToolbox and released under the project MIT license.
No third-party logos, marks, or brand assets are included.

| File | Purpose |
| --- | --- |
| `app-icon.png` / `app-icon.ico` | Window icon and Windows executable icon. |
| `app-icon.svg` | Vector master of the icon (kept for future reference; clean trace with no transforms — the shipped icon is the original artwork). |
| `logo-light.svg` / `logo-dark.svg` | Vector masters of the top-bar lockups (kept for future reference; only the wordmark paths carry `translate(-20 0)` — the seal keeps its original geometry). |
| `logo-light.png` | Top-bar lockup for the Light theme (warm beige + red). |
| `logo-dark.png` | Top-bar lockup for the Dark theme (graphite + cyan). |
| `banner-light.png` | Home banner for the Light theme, reusing the top-bar lockup. |
| `banner-dark.png` | Home banner for the Dark theme, reusing the top-bar lockup. |

The SVGs are auto-traced from the PNGs with VTracer and lightly cleaned
(deduplicated paths, dropped corner speckles, wordmark nudge recorded as a
`translate` transform). The banner PNGs are reproducible from the logo
PNGs with `scripts/make-banners.py` (requires Pillow).

Mark concept: the historical P7m container name, a signature flourish, and a generic
notary-seal accent. The artwork is original and intentionally generic; third-party
company logos and brand assets are not included.
