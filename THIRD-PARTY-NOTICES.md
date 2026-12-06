# Third-party notices

P7mLinuxToolbox is distributed under the MIT license (see `LICENSE`). It uses the
following third-party packages. This file is shipped with release archives and the
`P7mLinuxToolbox.Core` NuGet package.

| Package | Version | License | Copyright |
|---|---|---|---|
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 12.0.4 | MIT | Copyright 2013-2026 The AvaloniaUI Project |
| AvaloniaUI.DiagnosticsSupport | 2.2.1 | MIT | Copyright 2019-2026 AvaloniaUI OÜ — Debug builds only |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | (c) .NET Foundation and Contributors |
| Docnet.Core | 2.6.0 | MIT | Modestas Petravicius |
| PDFium (native, via Docnet.Core) | 2023 build | BSD-3-Clause + bundled third-party licenses | Copyright 2014 The PDFium Authors; full text in release archives as `PDFium-LICENSE.txt` |
| PdfPig | 0.1.16 | Apache-2.0 | UglyToad |
| PCSC (pcsc-sharp) | 7.0.1 | BSD-2-Clause | Copyright (c) 2007-2024 Daniel Mueller |
| SimpleSign.Core, SimpleSign.CAdES, SimpleSign.PAdES, SimpleSign.XAdES, SimpleSign.Signers.Pkcs11 | 0.19.0 | MIT | Copyright © SimpleSign Contributors |
| BouncyCastle.Cryptography | 2.7.0 | MIT | Copyright © Legion of the Bouncy Castle Inc. 2000-2026 |

Package metadata, source links and the full license texts for the MIT and
Apache-2.0 packages are available from <https://www.nuget.org/> for the versions
listed above.

## PCSC (pcsc-sharp) 7.0.1

The GUI uses PCSC (pcsc-sharp) for smart-card ATR detection through the system
PC/SC resource manager. Its BSD-2-Clause license requires the copyright notice,
conditions and disclaimer to be reproduced in binary distributions:

```text
Copyright (c) 2007-2024 Daniel Mueller <daniel@danm.de>
All rights reserved.

Redistribution and use in source and binary forms, with or without modification,
are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this
   list of conditions and the following disclaimer.
2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.

Changes to this license can be made only by the copyright author with
explicit written consent.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND
ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED
WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR
ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES
(INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES;
LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON
ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS
SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

## MIT-licensed packages

The following standard MIT license text applies to the MIT-licensed packages
listed above; the copyright holders are listed in the table.

```text
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## PdfPig (Apache-2.0)

PdfPig is licensed under the Apache License, Version 2.0. A copy of the license is
available at <https://www.apache.org/licenses/LICENSE-2.0>.

## PDFium (native, via Docnet.Core)

Release archives ship the PDFium shared library used for PDF preview. PDFium is
distributed under a BSD-3-Clause license together with the licenses of its bundled
components (libpng, LibTIFF, Anti-Grain Geometry, FreeType, lcms, OpenJPEG, zlib,
libjpeg-turbo/IJG and ICU). The complete license text is copied from the Docnet.Core
package into each platform archive as `PDFium-LICENSE.txt`.

## Inter font (Avalonia.Fonts.Inter)

The embedded Inter font is licensed under the SIL Open Font License, Version 1.1.
A copy of the license is available at <https://openfontlicense.org>.

The app icon and wordmark SVG masters (`src/P7mLinuxToolbox.Gui/Assets/*.svg`)
also reference Inter (with a generic `sans-serif` fallback) so the branding needs
no proprietary font. The shipped PNG/ICO renders contain no font software.
