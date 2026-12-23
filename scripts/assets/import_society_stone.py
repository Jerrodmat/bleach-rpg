"""Run once after normal editor import in disposable QA/export stage; no source/save modifications."""
from pathlib import Path
import sys
folder = Path(sys.argv[1]) / 'art/society/stone-detail'
for name in ('japanese_stone_wall_arm_1k.png.import','japanese_stone_wall_nor_gl_1k.png.import'):
    path = folder/name
    lines = path.read_text().splitlines()
    settings = {
        'compress/mode':'0', 'compress/normal_map':'1' if 'nor_gl' in name else '2',
        'mipmaps/generate':'true', 'detect_3d/compress_to':'0', 'process/fix_alpha_border':'false'
    }
    seen=set()
    for i,line in enumerate(lines):
        key=line.partition('=')[0]
        if key in settings:
            lines[i]=key+'='+settings[key]
            seen.add(key)
    assert seen==settings.keys(), (path,seen,settings.keys())
    path.write_text('\n'.join(lines)+'\n')
    print(path,settings)
