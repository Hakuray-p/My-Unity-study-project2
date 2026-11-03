from pathlib import Path
import re,csv
root=Path.cwd(); assets=root/'Assets'; text_ext={'.unity','.prefab','.asset','.mat','.controller','.anim','.overrideController','.playable','.terrain'}
guid_path={}; path_guid={}
for meta in assets.rglob('*.meta'):
 m=re.search(r'^guid: ([0-9a-f]+)$',meta.read_text(encoding='utf-8',errors='ignore'),re.M)
 if m:
  rel=str(meta.relative_to(root))[:-5].replace('\\','/'); path_guid[rel]=m.group(1); guid_path[m.group(1)]=rel
refs={}
for file in assets.rglob('*'):
 if not file.is_file() or file.suffix.lower() not in text_ext: continue
 owner=path_guid.get(file.relative_to(root).as_posix())
 if not owner: continue
 refs[owner]=set(re.findall(r'guid: ([0-9a-f]{32})',file.read_text(encoding='utf-8',errors='ignore')))
keep=set(); stack=[path_guid.get(x) for x in ('Assets/Scenes/One_City_DAY.unity','Assets/Scenes/HD_2D_Night.unity')]
while stack:
 g=stack.pop()
 if not g or g in keep: continue
 keep.add(g); stack.extend(refs.get(g,set()))
prefix='Assets/素材/素材1/Environment/'
rows=[]
for g,path in guid_path.items():
 if not(path.startswith(prefix) and path.endswith('.prefab')): continue
 users=[guid_path.get(owner,owner) for owner,children in refs.items() if g in children]
 rows.append({'Guid':g,'Path':path,'InTargetSceneClosure':g in keep,'ReferenceCount':len(users),'ReferencedBy':'; '.join(users),'DeleteCandidate':g not in keep and not users})
out=root/'建筑资源依赖闭包审计.csv'
with out.open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.DictWriter(f,fieldnames=list(rows[0])); w.writeheader(); w.writerows(sorted(rows,key=lambda x:x['Path']))
print('Building prefabs:',len(rows)); print('Target closure:',sum(x['InTargetSceneClosure'] for x in rows)); print('Delete candidates:',sum(x['DeleteCandidate'] for x in rows)); print('Output:',out)