"""Check release artifacts against the source payloads and original SDK DLLs."""
import hashlib
import json
from pathlib import Path
import tarfile

root = Path(__file__).resolve().parents[1]
workspace = root.parent
package = root / 'package'
output = workspace / 'Output'
project = output / 'SomniumSpaceSDK_3.2.1_SteamLogin'
count = 0
with tarfile.open(output / 'SomniumSteamLogin-1.0.0.unitypackage', 'r:gz') as archive:
    members = {member.name: member for member in archive.getmembers()}
    for name in members:
        if not name.endswith('/pathname'):
            continue
        prefix = name.removesuffix('/pathname')
        path = archive.extractfile(name).read().decode()
        if not path.startswith('Assets/SomniumSteamLogin') or '..' in Path(path).parts:
            raise SystemExit('Unexpected package path: ' + path)
        source = package / path
        assert archive.extractfile(prefix + '/asset.meta').read() == source.with_name(source.name + '.meta').read_bytes(), path
        if source.is_file():
            expected = source.read_bytes()
            assert archive.extractfile(prefix + '/asset').read() == expected, path
            assert (project / path).read_bytes() == expected, 'SDK copy payload mismatch: ' + path
            count += 1
for path in (workspace / 'SomniumSpaceSDK_3.2.1/Assets/Plugins/SomniumSpace').rglob('*.dll'):
    relative = path.relative_to(workspace / 'SomniumSpaceSDK_3.2.1')
    assert (project / relative).read_bytes() == path.read_bytes(), 'SDK DLL modified: ' + str(relative)
for name, digest in json.loads((output / 'SHA256SUMS.json').read_text()).items():
    assert hashlib.file_digest((output / name).open('rb'), 'sha256').hexdigest() == digest, name
print(f'PASS: {count} packaged assets match the ready-to-open SDK copy; all original SDK DLLs unchanged; release hashes match')
