"""Produce a Unity add-on and a separate ready-to-open SDK copy."""
import argparse
import gzip
import hashlib
import io
import json
from pathlib import Path
import shutil
import tarfile
import uuid
import zipfile

ROOT = Path(__file__).resolve().parents[1]
WORKSPACE = ROOT.parent
parser = argparse.ArgumentParser()
parser.add_argument('--copy-sdk', action='store_true')
args = parser.parse_args()
assets = ROOT / 'package/Assets/SomniumSteamLogin'
editor = assets / 'Editor'
payload = editor / 'Payload'
payload.mkdir(parents=True, exist_ok=True)
for source, target in [
    (ROOT / 'src/Shared/BridgeProtocol.cs', editor / 'BridgeProtocol.cs'),
    (ROOT / 'src/Shared/WindowsPipeSecurity.cs', editor / 'WindowsPipeSecurity.cs'),
    (ROOT / 'src/Editor/SomniumSteamLoginWindow.cs', editor / 'SomniumSteamLoginWindow.cs'),
    (ROOT / 'build/SomniumSteamLogin.Helper.exe', payload / 'SomniumSteamLogin.Helper.exe.bytes'),
]:
    shutil.copyfile(source, target)
for name in ['Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll', 'WebView2Loader.dll']:
    shutil.copyfile(ROOT / 'dependencies/WebView2' / name, payload / (name + '.bytes'))
shutil.copyfile(ROOT / 'dependencies/WebView2/LICENSE.txt', assets / 'WebView2-LICENSE.txt')
shutil.copyfile(WORKSPACE / 'LICENSE', assets / 'LICENSE.txt')
shutil.copyfile(WORKSPACE / 'THIRD_PARTY_NOTICES.md', assets / 'THIRD_PARTY_NOTICES.txt')
shutil.copyfile(WORKSPACE / 'PUBLICATION_REVIEW.ja.md', assets / 'PUBLICATION_REVIEW.ja.txt')
package_readme = (ROOT / 'README.ja.md').read_text(encoding='utf-8')
for before, after in {
    '../PUBLICATION_REVIEW.ja.md': 'PUBLICATION_REVIEW.ja.txt',
    '../LICENSE': 'LICENSE.txt',
    '../THIRD_PARTY_NOTICES.md': 'THIRD_PARTY_NOTICES.txt',
}.items():
    package_readme = package_readme.replace(before, after)
(assets / 'README.ja.txt').write_text(package_readme, encoding='utf-8')
(editor / 'SomniumSteamLogin.Editor.asmdef').write_text(json.dumps({
    'name': 'SomniumSteamLogin.Editor', 'rootNamespace': 'SomniumSteamLogin',
    'includePlatforms': ['Editor'], 'autoReferenced': True,
}, indent=2) + '\n', encoding='utf-8')

package_root = ROOT / 'package'
paths = [assets] + sorted(assets.rglob('*'))
for path in paths:
    if path.suffix == '.meta':
        continue
    relative = path.relative_to(package_root).as_posix()
    guid = uuid.uuid5(uuid.NAMESPACE_URL, 'somnium-steam-login-v1/' + relative).hex
    meta = 'fileFormatVersion: 2\nguid: ' + guid + '\n'
    if path.is_dir():
        meta += 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    elif path.suffix == '.cs':
        meta += 'MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    else:
        importer = 'AssemblyDefinitionImporter' if path.suffix == '.asmdef' else 'TextScriptImporter'
        meta += importer + ':\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    path.with_name(path.name + '.meta').write_text(meta, encoding='utf-8')

dist = WORKSPACE / 'Output'
dist.mkdir(exist_ok=True)
unitypackage = dist / 'SomniumSteamLogin-1.0.1.unitypackage'
# Set FNAME explicitly to Unity's inner TAR name, not the outer output filename.
with unitypackage.open('wb') as out, gzip.GzipFile(filename='archtemp.tar', fileobj=out, mode='wb', mtime=0) as zipped, tarfile.open(fileobj=zipped, mode='w', format=tarfile.GNU_FORMAT) as archive:
    for path in [assets] + sorted(assets.rglob('*')):
        if path.suffix == '.meta':
            continue
        meta_path = path.with_name(path.name + '.meta')
        guid = next(line.split(': ', 1)[1] for line in meta_path.read_text().splitlines() if line.startswith('guid: '))
        # Match Unity's own export: GNU TAR, explicit GUID directories, and
        # archtemp.tar in the gzip header (not the outer .unitypackage name).
        directory = tarfile.TarInfo(guid)
        directory.type = tarfile.DIRTYPE
        directory.mode = 0o755
        archive.addfile(directory)
        entries = {}
        if path.is_file():
            entries['asset'] = path.read_bytes()
        entries['asset.meta'] = meta_path.read_bytes()
        entries['pathname'] = path.relative_to(package_root).as_posix().encode()
        for name, data in entries.items():
            info = tarfile.TarInfo(guid + '/' + name)
            info.size = len(data)
            info.mode = 0o644
            archive.addfile(info, io.BytesIO(data))
with zipfile.ZipFile(dist / 'SomniumSteamLogin-1.0.1-Assets.zip', 'w', zipfile.ZIP_DEFLATED) as archive:
    for path in sorted(package_root.rglob('*')):
        if path.is_file():
            archive.write(path, path.relative_to(package_root).as_posix())
shutil.copyfile(ROOT / 'README.ja.md', dist / 'README.ja.md')
if args.copy_sdk:
    target = dist / 'SomniumSpaceSDK_3.2.1_SteamLogin'
    for name in ['Assets', 'Packages', 'ProjectSettings']:
        shutil.copytree(WORKSPACE / 'SomniumSpaceSDK_3.2.1' / name, target / name, dirs_exist_ok=True)
    shutil.copytree(assets, target / 'Assets/SomniumSteamLogin', dirs_exist_ok=True)
    shutil.copyfile(assets.with_name(assets.name + '.meta'), target / 'Assets/SomniumSteamLogin.meta')
hashes = {path.name: hashlib.file_digest(path.open('rb'), 'sha256').hexdigest()
          for path in sorted(dist.iterdir()) if path.is_file() and path.name != 'SHA256SUMS.json'}
(dist / 'SHA256SUMS.json').write_text(json.dumps(hashes, indent=2) + '\n', encoding='utf-8')
print('Packaged:', unitypackage)
print('Original SDK was only read. Generated files are under SteamLoginExtension/ and Output/.')
