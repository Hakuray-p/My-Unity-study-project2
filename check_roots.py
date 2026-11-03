from pathlib import Path
import re
root=Path.cwd(); assets=root/'Assets'; path_guid={}
for meta in assets.rglob('*.meta'):
    m=re.search(r'^guid: ([0-9a-f]+)$',meta.read_text(encoding='utf-8',errors='ignore'),re.M)
    if m: path_guid[meta.with_suffix('').relative_to(root).as_posix()]=m.group(1)
for p in ['Assets/Scenes/One_City_DAY.unity','Assets/Scenes/HD_2D_Night.unity']:
 print(p,path_guid.get(p),Path(p).exists())