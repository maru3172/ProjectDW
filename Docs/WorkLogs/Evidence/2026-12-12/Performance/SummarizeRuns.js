// 사용: node SummarizeRuns.js Runs Before After  → 접두사별(Before-RunN.txt 등) 회차 평균·표준편차·최소~최대
const fs=require('fs'),path=require('path');const [dir,...prefixes]=process.argv.slice(2);
const keys=['mainMs avg','median','p99','max','mainFpsAvg','mainFps1%Low','gcBytesPerFrame','hitchesOver50ms','wallFps'];
function value(line,key){
  const at=line.indexOf(' '+key+'=');if(at<0)return undefined;
  return parseFloat(line.slice(at+key.length+2));
}
const stat=a=>{const n=a.length,m=a.reduce((s,x)=>s+x,0)/n,sd=n>1?Math.sqrt(a.reduce((s,x)=>s+(x-m)**2,0)/(n-1)):0;return {m,sd,min:Math.min(...a),max:Math.max(...a)};};
for(const w of ['idle','combat']){
  console.log(`## ${w}`);console.log(['지표',...prefixes.map(p=>p+' 평균±SD [최소~최대]')].join(' | '));
  const data={};
  for(const p of prefixes){
    const files=fs.readdirSync(dir).filter(f=>f.startsWith(p+'-Run')&&f.endsWith('.txt')&&/^\d+$/.test(f.slice(p.length+4,-4)));
    data[p]=files.map(f=>fs.readFileSync(path.join(dir,f),'utf8').split(/\r?\n/).find(l=>l.startsWith(w+':')));
  }
  for(const k of keys){
    console.log([k,...prefixes.map(p=>{const s=stat(data[p].map(l=>k==='mainMs avg'?value(l,'mainMs avg'):value(l,k)));return `${s.m.toFixed(2)}±${s.sd.toFixed(2)} [${s.min}~${s.max}] n=${data[p].length}`;})].join(' | '));
  }
}
