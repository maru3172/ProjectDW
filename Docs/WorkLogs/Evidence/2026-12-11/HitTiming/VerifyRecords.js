const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=process.cwd(), dir='Docs/WorkLogs/Evidence/2026-12-11/HitTiming/';
function walk(p){return fs.readdirSync(p,{withFileTypes:true}).flatMap(x=>x.isDirectory()?walk(path.join(p,x.name)):[path.join(p,x.name).replaceAll('\\','/')]);}
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const evidence=[...walk('Docs/WorkLogs/Evidence/2026-12-11/CharacterAttacks/ActionBody'),...walk('Docs/WorkLogs/Evidence/2026-12-11/CharacterAttacks/CardSelection'),...walk(dir)].filter(p=>!p.endsWith('/Inventory.md')&&!p.endsWith('/DocumentationChecks.json'));
let failures=[],links=0;
const docs=walk('Docs/WorkLogs').filter(p=>p.endsWith('.md'));
for(const p of docs){const s=fs.readFileSync(p,'utf8');for(const m of s.matchAll(/\]\(([^\n)]+)\)/g)){let t=m[1].trim().replace(/^<|>$/g,'');if(/^(https?:|mailto:|#)/i.test(t))continue;t=t.split('#')[0].replace(/:\d+$/,'');try{t=decodeURIComponent(t);}catch{}if(!t)continue;links++;if(!fs.existsSync(path.resolve(path.dirname(p),t)))failures.push(p+' -> '+t);}}
const sources=fs.readFileSync(dir+'SourceState.csv','utf8').trim().split(/\r?\n/).slice(1);
for(const row of sources){const cols=[...row.matchAll(/"([^"]*)"/g)].map(x=>x[1]);if(!fs.existsSync(cols[0])||hash(cols[0])!==cols[2])failures.push('source hash '+cols[0]);}
const result={checkedAtKst:new Date(Date.now()+9*3600000).toISOString().slice(0,19)+'+09:00',markdownFiles:docs.length,localLinks:links,latestSources:sources.length,evidenceFiles:evidence.length,failures};
fs.writeFileSync(dir+'DocumentationChecks.json',JSON.stringify(result,null,2));
const lines=['# 최신 타격 입력·전신/카드 후속 증거','', '원본은 당시 결과/실패를 함께 보존한다. 이전 CharacterAttacks/Inventory.md와 Tactics/FollowupInventory.md는 과거 단계의 목록이며 이 목록이 덮어쓰지 않는다. 소스는 SourceState.csv, 최신 기능/커밋/한계는 작업 기록 참조.','', '| 파일 | Bytes | SHA256 |','|---|---:|---|',...evidence.sort().map(p=>'| ['+path.basename(p)+']('+path.relative(dir,p).replaceAll('\\','/')+') | '+fs.statSync(p).size+' | '+hash(p)+' |')];
fs.writeFileSync(dir+'Inventory.md',lines.join('\n')+'\n');console.log(JSON.stringify(result));if(failures.length)process.exitCode=1;
