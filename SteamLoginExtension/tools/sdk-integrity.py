"""Record/check every original SDK file without writing into the SDK."""
import argparse
import hashlib
import json
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sdk = root / 'SomniumSpaceSDK_3.2.1'
manifest = root / 'SteamLoginExtension/verification/original-sdk-sha256.json'
parser = argparse.ArgumentParser()
parser.add_argument('--record', action='store_true')
args = parser.parse_args()
files = {p.relative_to(sdk).as_posix(): hashlib.file_digest(p.open('rb'), 'sha256').hexdigest()
         for p in sorted(sdk.rglob('*')) if p.is_file()}
if args.record:
    if manifest.exists():
        raise SystemExit('Baseline already exists; refusing to overwrite it.')
    manifest.write_text(json.dumps(files, indent=2) + '\n', encoding='utf-8')
else:
    baseline = json.loads(manifest.read_text(encoding='utf-8'))
    changes = sorted(k for k in baseline.keys() | files.keys() if baseline.get(k) != files.get(k))
    if changes:
        raise SystemExit('Original SDK changed: ' + '\n'.join(changes))
print(f'Original SDK: {len(files)} files, ' + ('baseline recorded' if args.record else 'all hashes unchanged'))
