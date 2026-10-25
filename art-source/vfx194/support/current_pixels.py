"""Hash the current texture's decoded RGBA bytes without changing any image."""
from pathlib import Path
import hashlib,json
from PIL import Image
here=Path(__file__).resolve().parent
rows=json.loads((here/'current-textures.json').read_text(encoding='utf-8'))
for row in rows.values():
    with Image.open(row['file']) as image:
        rgba=image.convert('RGBA')
        row.update(width=rgba.width,height=rgba.height,rgbaSHA256=hashlib.sha256(rgba.tobytes()).hexdigest())
(here/'current-texture-pixels.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
