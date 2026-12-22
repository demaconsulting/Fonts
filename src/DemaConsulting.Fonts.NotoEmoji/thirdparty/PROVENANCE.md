# Provenance of the Noto Emoji Font

This document records where the font file embedded in the `DemaConsulting.Fonts.NotoEmoji` package came from. It is
embedded in the assembly (read it with `NotoEmojiFonts.Collection.Provenance`) and packed in the NuGet package as
`licenses/thirdparty/PROVENANCE.md`. The folder is named `thirdparty` so that the spelling and Markdown checks of the
repository skip the vendored files.

## Noto Emoji Regular 3.006 (monochrome)

- **Font**: `NotoEmoji-Regular.ttf`, family "Noto Emoji", Regular, TrueType outlines (`glyf`). It is the monochrome
  (black and white) emoji font: it has no `COLR`, `CBDT`, `sbix`, or `SVG ` table, so every glyph is a single-color
  outline that takes the text color
- **Project**: Noto Emoji, monochrome, <https://github.com/googlefonts/emoji-bw> (the Google Fonts catalog entry is
  `ofl/notoemoji` at <https://github.com/google/fonts/tree/main/ofl/notoemoji>)
- **Version**: 3.006 (`Version 3.006` and `3.006;GOOG;NotoEmoji-Regular` in the `name` table; copyright line
  "Copyright 2013-2026 Google LLC")
- **Source**: the static `NotoEmoji-Regular.ttf` of the Google Fonts "Download family" archive, which is listed as
  `static/NotoEmoji-Regular.ttf` in the manifest
  `https://fonts.google.com/download/list?family=Noto%20Emoji` and is served from
  `https://fonts.gstatic.com/s/notoemoji/v65/bMrnmSyK7YY-MEu6aWjPDs-ar6uWaGWuob-r0jwvS-FGJCMY.ttf` (886,572 bytes,
  SHA-256 `24AAA2A20C9C06FFE9BF04284BFD1F14376A329D10122F902ABE2770817EB504`)
- **Why not the `googlefonts/noto-emoji` repository**: that repository hosts only the color emoji fonts
  (`NotoColorEmoji` and the COLRv1 variants). The old monochrome `NotoEmoji-Regular.ttf` (version 1.05, 2015) was
  removed from it in commit `1442f6acc8463c428c8b38fc558e87c28d8efa5b` ("Remove outdated NotoEmoji-Regular.ttf",
  2022-04-03) and is outdated. The monochrome font is now developed in `googlefonts/emoji-bw`, whose release
  `v3.000` (`NotoEmoji.wght.ttf.zip`, the archive that the `google/fonts` metadata names) was not reachable when this
  package was made (HTTP 404). The Google Fonts static file is therefore the only official source of version 3.006.
- **Cross-check against the `google/fonts` repository**: `ofl/notoemoji` there holds the variable font
  `NotoEmoji[wght].ttf` (version 3.002; 1,982,596 bytes; SHA-256
  `DE6C18832938AFC99CAF132B39D6A30A19BAC7F2E812E28DB2535B4608D27551`; last font update in commit
  `b979dba422e445492b0eb9951ac52ee0b4d648c3`, 2024-06-05, "Update Noto Emoji to the 3.002 release"). It is an older
  version and a variable font, so it does not contain the bytes of this file: Google Fonts serves a newer build
  (3.006) through its API than the repository holds. This package does not use it, because a static instance cut from it
  would be a derived file that cannot be reproduced bit for bit.
- **Retrieved**: 2026-12-21 (downloaded from the URL above; the SHA-256 was computed on the downloaded bytes)
- **Modification**: none; the file is the unmodified static file
- **License**: SIL Open Font License, Version 1.1 (`OFL.txt`), SPDX identifier `OFL-1.1`. Copyright 2013 Google LLC
  (the font's `name` table says "Copyright 2013-2026 Google LLC"); the font states no Reserved Font Name.

## License text

`OFL.txt` is the `OFL.txt` of the same Google Fonts "Download family" archive (the manifest
`https://fonts.google.com/download/list?family=Noto%20Emoji`, 4423 bytes with CRLF line endings, SHA-256
`AB2DCC4DE7EDCCB08A7E453BB88DD21BD3035FD5E8C9A2E977368B0BA3992281`). The only change is that the line endings were
converted from CRLF to LF, as the repository stores all text files with LF; the shipped file has 4330 bytes and the
SHA-256 `041EF83A3C8EDB985EFB5EA73A0018141F076FF411F80ED8180C5DAC70C37FBA`. The `google/fonts` copy of the same file
(`ofl/notoemoji/OFL.txt`) differs only in the address of the FAQ (`https://scripts.sil.org/OFL` instead of
`https://openfontlicense.org`). The license allows bundling, embedding, and redistributing the font with software,
provided that the copyright notice and the license text accompany it and that the font is not sold by itself. This
package satisfies the condition by shipping `OFL.txt` and this document in the NuGet package under
`licenses/thirdparty/`, and by returning the license text from `NotoEmojiFonts.Collection.LicenseText`.

## Coverage

The font maps the emoji and a few dingbats, not the Latin alphabet. It has 1,512 mapped code points in 1,914 glyphs. The
tests assert U+274C (cross mark), U+2705 (check mark button), and the common emoji U+1F600, U+1F44D, U+2764, and
U+1F525, and that the font is monochrome. The check marks and crosses U+2713, U+2717, U+2718, U+2610, and U+2612 are
not mapped; they are provided by the Noto Symbols package.

## SHA-256 of the files

The checksum below is the contract that the tests verify: the embedded font must hash to the value recorded here. The
line holds the lowercase SHA-256 checksum, two spaces, and the file name.

```text
24aaa2a20c9c06ffe9bf04284bfd1f14376a329d10122f902abe2770817eb504  NotoEmoji-Regular.ttf
```

Size in bytes: NotoEmoji-Regular 886572.

## Updating

Download the new static file from the Google Fonts "Download family" archive (or from `googlefonts/emoji-bw` once its
releases are reachable again), verify its SHA-256, replace it, update this document (version, source, and the checksum
above), the font table in `NotoEmojiFonts.cs`, and the test expectations that name the version, then run the tests of
the package and the OTS tests, which embed the very file that ships. The URL contains a version segment (`v65`) that
Google changes when it publishes a new build, so the file at the URL may not stay identical to the vendored file; the
vendored file and its recorded checksum are the reference.
