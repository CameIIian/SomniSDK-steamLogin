"""Fetch the pinned Microsoft package; no installer or global state changes."""
import hashlib
import io
import json
from pathlib import Path
import urllib.request
import zipfile

VERSION = '1.0.3650.58'
ROOT = Path(__file__).resolve().parents[1]
URL = f'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/{VERSION}/microsoft.web.webview2.{VERSION}.nupkg'
data = urllib.request.urlopen(URL, timeout=90).read()
destination = ROOT / 'dependencies' / 'WebView2'
destination.mkdir(parents=True, exist_ok=True)
with zipfile.ZipFile(io.BytesIO(data)) as package:
    for source, target in {
        'lib/net462/Microsoft.Web.WebView2.Core.dll': 'Microsoft.Web.WebView2.Core.dll',
        'lib/net462/Microsoft.Web.WebView2.WinForms.dll': 'Microsoft.Web.WebView2.WinForms.dll',
        'runtimes/win-x64/native/WebView2Loader.dll': 'WebView2Loader.dll',
        'LICENSE.txt': 'LICENSE.txt',
    }.items():
        (destination / target).write_bytes(package.read(source))
(destination / 'provenance.json').write_text(json.dumps({
    'package': 'Microsoft.Web.WebView2', 'version': VERSION, 'url': URL,
    'sha256': hashlib.sha256(data).hexdigest(),
}, indent=2) + '\n', encoding='utf-8')
print('Fetched Microsoft.Web.WebView2', VERSION, hashlib.sha256(data).hexdigest())
