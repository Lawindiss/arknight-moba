"""Canonicalize actual ZIP headers before signing; preserve a stored Android resource table."""
import pathlib, sys, zipfile

root = pathlib.Path(__file__).resolve().parent
assert root == pathlib.Path('__ARK_BUILD_STAGE__/android').resolve(), 'Unexpected Android stage'
source, target = map(pathlib.Path, sys.argv[1:3])
assert source.is_absolute() and target.is_absolute(), 'Absolute APK build paths required'
assert source.resolve().is_relative_to(root / 'build') and target.resolve().is_relative_to(root / 'build'), 'APK path escaped fresh build output'
assert source.resolve() != target.resolve()
assert not target.exists(), 'Refusing to overwrite an existing normalized APK'
seen = set()
with zipfile.ZipFile(source) as original, zipfile.ZipFile(target, 'w', allowZip64=False) as output:
    for item in original.infolist():
        # orig_filename preserves backslashes that Windows ZipInfo.filename silently normalizes.
        name = item.orig_filename.replace('\\', '/')
        assert name and not name.startswith('/') and all(p not in ('', '.', '..') for p in name.split('/')), name
        assert name not in seen, 'Duplicate canonical ZIP entry: ' + name
        seen.add(name)
        entry = zipfile.ZipInfo(name, item.date_time)
        entry.compress_type = zipfile.ZIP_STORED if name == 'resources.arsc' else item.compress_type
        entry.external_attr = item.external_attr
        output.writestr(entry, original.read(item), compresslevel=6)
with zipfile.ZipFile(target) as check:
    assert all('\\' not in item.orig_filename for item in check.infolist())
    assert check.getinfo('resources.arsc').compress_type == zipfile.ZIP_STORED
    assert len(check.namelist()) == len(seen)
print('Canonical Android ZIP paths verified; resources.arsc is stored uncompressed.')
