from pathlib import Path
import re
root=Path.cwd(); assets=root/'Assets'; path_guid={}; guid_path={}
for meta in assets.rglob('*.meta'):
 m=re.search(r'^guid: ([0-9a-f]+)$',meta.read_text(encoding='utf-8',errors='ignore'),re.M)
 if m:
  rel=str(meta.relative_to(root))[:-5].replace('\\','/'); path_guid[rel]=m.group(1); guid_path[m.group(1)]=rel
for p in ['Assets/Scenes/One_City_DAY.unity','Assets/Scenes/HD_2D_Night.unity']:
 text=Path(p).read_text(encoding='utf-8',errors='ignore'); refs=set(re.findall(r'guid: ([0-9a-f]{32})',text)); env=[guid_path[g] for g in refs if g in guid_path and guid_path[g].startswith('Assets/素材/素材1/Environment/') and guid_path[g].endswith('.prefab')]; print(p,len(env),len(refs)); print('\n'.join(env[:10]))