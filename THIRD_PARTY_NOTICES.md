# License scope and third-party notices

The root MIT license applies to the original extension code, tests, build tools,
and documentation authored for SomniSDK-steamLogin. It does not license the
Somnium Space SDK, Unity, Steam, Microsoft WebView2, or other third-party assets.
No rights to their names, logos, services, or SDKs are granted by this project.

## Somnium Space SDK / Unity / Steam

The original SDK project, its DLLs, sample avatars, scenes, assets, Unity package
cache, and modified project copies are not part of the public source repository.
Obtain the SDK and Unity from their respective official distributors. Their own
terms continue to apply. The extension is unofficial and has no claimed
endorsement or authorization from Somnium Space, Valve, or Microsoft.

SDK download documentation:
https://somniumspace.com/en/documentation/getting-started/download-install

Platform terms and the publication review:
[PUBLICATION_REVIEW.ja.md](PUBLICATION_REVIEW.ja.md)

## Microsoft.Web.WebView2

The build fetches Microsoft.Web.WebView2 1.0.3650.58 from the official NuGet feed:
https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.3650.58/microsoft.web.webview2.1.0.3650.58.nupkg

The downloaded package SHA-256 is
`911a472128c82ac8baa0c486c23342cc9dd6e7dc50d754e676726642ca065c60`.
Dependency binaries are excluded from Git. The generated add-on includes the
package's `LICENSE.txt` as `WebView2-LICENSE.txt`. Its license is reproduced below.
The separately installed WebView2 Runtime is not bundled or relicensed here.

> Copyright (C) Microsoft Corporation. All rights reserved.
>
> Redistribution and use in source and binary forms, with or without
> modification, are permitted provided that the following conditions are
> met:
>
>    * Redistributions of source code must retain the above copyright
> notice, this list of conditions and the following disclaimer.
>    * Redistributions in binary form must reproduce the above
> copyright notice, this list of conditions and the following disclaimer
> in the documentation and/or other materials provided with the
> distribution.
>    * The name of Microsoft Corporation, or the names of its contributors
> may not be used to endorse or promote products derived from this
> software without specific prior written permission.
>
> THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
> "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
> LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
> A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
> OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
> SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
> LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
> DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
> THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
> (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
> OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
