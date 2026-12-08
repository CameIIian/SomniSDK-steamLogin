"""Check release artifacts against the source payloads and original SDK DLLs."""
import hashlib
import argparse
import gzip
import json
from pathlib import Path
import tarfile

root = Path(__file__).resolve().parents[1]
workspace = root.parent
package = root / 'package'
output = workspace / 'Output'
project = output / 'SomniumSpaceSDK_3.2.1_SteamLogin'
count = 0
parser = argparse.ArgumentParser()
parser.add_argument('--archive', type=Path, default=output / 'SomniumSteamLogin-1.0.1.unitypackage')
args = parser.parse_args()
# gzip's default FNAME is the output filename. Unity expects its inner TAR name,
# so a valid gzip/tar round trip alone is insufficient to validate a unitypackage.
with args.archive.open('rb') as stream:
    header = stream.read(10)
    assert header[:3] == b'\x1f\x8b\x08', 'Invalid GZIP header'
    flags = header[3]
    if flags & 4:
        extra_size = int.from_bytes(stream.read(2), 'little')
        stream.read(extra_size)
    inner_name = bytearray()
    if flags & 8:
        while True:
            char = stream.read(1)
            assert char, 'Truncated GZIP filename'
            if char == b'\0': break
            inner_name.extend(char)
            assert len(inner_name) < 256, 'Invalid GZIP filename'
    assert inner_name == b'archtemp.tar', 'Unity GZIP internal filename must be archtemp.tar (not the .unitypackage filename)'
with gzip.open(args.archive, 'rb') as stream:
    tar_header = stream.read(512)
    assert tar_header[257:265] == b'ustar  \x00', 'Expected Unity-compatible GNU TAR header'
with tarfile.open(args.archive, 'r:gz') as archive:
    members = {member.name: member for member in archive.getmembers()}
    assert len(members) == len(archive.getmembers()), 'Duplicate archive member'
    directories = {name for name, member in members.items() if member.isdir()}
    assert directories, 'Unity requires explicit GUID directory entries to discover assets'
    records = {name.split('/')[0] for name in members}
    assert records == directories, 'Missing GUID directory header: Unity would omit package records'
    paths = set()
    for name in members:
        if not name.endswith('/pathname'):
            continue
        prefix = name.removesuffix('/pathname')
        assert prefix in directories, 'Missing GUID directory header: ' + prefix
        assert all(members[prefix + '/' + entry].isfile() for entry in ['pathname', 'asset.meta']), prefix
        path = archive.extractfile(name).read().decode()
        if (path != 'Assets/SomniumSteamLogin' and not path.startswith('Assets/SomniumSteamLogin/')) or '..' in Path(path).parts:
            raise SystemExit('Unexpected package path: ' + path)
        assert path not in paths, 'Duplicate asset path: ' + path
        paths.add(path)
        source = package / path
        assert archive.extractfile(prefix + '/asset.meta').read() == source.with_name(source.name + '.meta').read_bytes(), path
        if source.is_file():
            assert members[prefix + '/asset'].isfile(), path
            expected = source.read_bytes()
            assert archive.extractfile(prefix + '/asset').read() == expected, path
            assert (project / path).read_bytes() == expected, 'SDK copy payload mismatch: ' + path
            count += 1
        else:
            assert b'folderAsset: yes' in archive.extractfile(prefix + '/asset.meta').read(), path
            assert prefix + '/asset' not in members, 'Folders have metadata, not a file asset'
    assert len(paths) == len(directories), 'Directory record without pathname'
    expected_paths = {p.relative_to(package).as_posix() for p in [package / 'Assets/SomniumSteamLogin'] + list((package / 'Assets/SomniumSteamLogin').rglob('*')) if p.suffix != '.meta'}
    assert paths == expected_paths, 'Archive is missing generated assets'
for path in (workspace / 'SomniumSpaceSDK_3.2.1/Assets/Plugins/SomniumSpace').rglob('*.dll'):
    relative = path.relative_to(workspace / 'SomniumSpaceSDK_3.2.1')
    assert (project / relative).read_bytes() == path.read_bytes(), 'SDK DLL modified: ' + str(relative)
for name, digest in json.loads((output / 'SHA256SUMS.json').read_text()).items():
    assert hashlib.file_digest((output / name).open('rb'), 'sha256').hexdigest() == digest, name
print(f'PASS: {count} packaged assets match the ready-to-open SDK copy; all original SDK DLLs unchanged; release hashes match')
