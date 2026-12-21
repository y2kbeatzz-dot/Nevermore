const $=s=>document.querySelector(s), grid=$('.grid'), mode=$('#mode'), pick=$('#pick'), fade=$('#fade'),choose=$('#choose')
const names=['Hierarchy','Project','Inspector','VRChat SDK','Console','Project folders','Workspace'], images=[], opacity=Array(names.length).fill(58)
let custom=null
let selected=0,theme=new URLSearchParams(location.search).get('theme')==='winter'?2:0
const colors=[['#0B0912','#231630','#F5E7FF'],['#140C13','#321B29','#FDEAF2'],['#0C131B','#1C2638','#E4F8FF']]
const icons=['Raven','Black Rose','Crescent Moon'],overrides=[]
const symbols=['M1 2l9 4 2 5 2-6 4-2 6 4-6 1-3 8-8 8 2-9-8 5 6-9-6-5 7 4z','M11 15Q1 13 2 5L8 7Q12-2 17 6L22 4Q22 14 13 15V18L21 15Q19 21 13 21V24H11V20Q5 20 3 15L11 18ZM7 8Q10 13 15 9Q11 10 7 8M9 6Q13 5 15 8Q14 3 9 6','M16 1A11 11 0 1 0 23 16A10 10 0 0 1 16 1M19 4L20 7L23 8L20 9L19 12L18 9L15 8L18 7Z'].map(d=>'<svg viewBox="0 0 24 24" aria-hidden="true"><path fill-rule="evenodd" d="'+d+'"/></svg>')
const choices=['Theme default',...icons].map((title,i)=>{const b=document.createElement('button');b.innerHTML=(symbols[i-1]||'')+title;b.onclick=()=>{overrides[selected]=i-1;render()};$('#motifs').append(b);return b})
const snow=document.createElement('div');snow.className='snow'
const presets=[['Nocturne','#CC91E6',0],['Velvet Funeral','#E090A8',90],['Winter Eclipse','#8BC8D8',-58]]
const tabs=presets.map(([name,color],i)=>{
 const b=document.createElement('button')
 b.innerHTML='<i class="sw" style="--c:'+color+'"></i>'+name
 b.onclick=()=>{theme=i;custom=null;render()}
 $('#themes').append(b);return b
})
const panels=[['▾ Chapel','   ◇ Main Camera','   ✧ Moonlight','   ◇ Cathedral','   ◇ Pines'],['▾ Assets','   ▰ Materials','   ▰ Prefabs','   ▰ Textures','   ▰ Scenes'],['☑ Cathedral','▾ Transform','◇ Position','◇ Rotation','◇ Scale'],['▾ Builder','◇ Avatar','◇ Validation','◇ Content Manager','◇ Settings'],['▾ Messages','✓ Scene loaded','✓ Scripts compiled','◇ 0 warnings','◇ 0 errors'],['▾ Favorites','▾ Assets','▰ Avatars','▰ Worlds','▰ Packages']].map((items,i)=>{
 const b=document.createElement('button')
 b.className='panel'
 b.innerHTML='<i class="art"></i><strong>'+names[i]+'</strong>'+items.map(x=>'<span>'+x+'</span>').join('')+'<b></b>'
 b.onclick=()=>{selected=i;mode.selectedIndex=0;render()}
 grid.append(b);return b
})
grid.append(snow)
function active(){return mode.selectedIndex?panels.length:selected}
function render(){
 const n=active()
 snow.hidden=custom?custom.effect!=='Snow':theme!==2
 $('#selection').textContent=custom?custom.name+' · palette preview':''
 const [bg,dock,ink]=custom?[custom.background,custom.panel,custom.text]:colors[theme]
 $('#editor').style.background=bg
 $('#editor').style.setProperty('--dock',dock)
 $('#editor').style.setProperty('--ink',ink)
 choices.forEach((b,i)=>{b.disabled=n===panels.length;b.setAttribute('aria-pressed',i===1+(overrides[selected]??-1))})
 $('#motifs small').textContent=n===panels.length?'Select a panel to edit its icon':names[n]+' tab icon'
 tabs.forEach((b,i)=>b.setAttribute('aria-pressed',!custom&&i===theme))
 $('#editor').style.setProperty('--a',custom?custom.accent:presets[theme][1])
 ;[...panels,grid].forEach((b,i)=>{
 const art=i===panels.length?$('#shared'):b.querySelector('i')
 art.hidden=(n===panels.length)!==(i===panels.length)
 art.style.backgroundImage='url("'+(images[i]||'moon.webp')+'")'
 art.style.opacity=opacity[i]/100
 art.style.filter=images[i]?'none':'hue-rotate('+(presets[theme][2]+[0,-36,70,32,-70,95,0][i])+'deg)'
 art.style.backgroundPosition=images[i]?'center':['79% 45%','64% 100%','98% 50%','70% 30%','55% 80%','85% 100%','center'][i]
 art.style.backgroundSize=images[i]||i===panels.length?'cover':i===1?'auto 145%':'auto 120%'
 if(i<panels.length){
 const k=overrides[i]>=0?overrides[i]:theme
 b.querySelector('strong').innerHTML=symbols[k]+names[i]
 b.querySelector('strong').title=icons[k]
 b.setAttribute('aria-pressed',n===i)
 b.querySelector('b').textContent=n===i?'✓ Selected':n===panels.length?'Separate':'+ Select'
 }
 })
 fade.value=opacity[n]
 choose.textContent='↑ '+names[n]+' image'
 $('#hint').textContent=n===panels.length?'One image spans all six panels. Select a panel to return to Independent.':'Select a panel, then choose an image for it. Switch to Auto-cut to try one wallpaper across all six.'
}
mode.onchange=render
choose.onkeydown=e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();pick.click()}}
function setImage(url){const n=active();if(images[n])URL.revokeObjectURL(images[n]);images[n]=url;render()}
pick.onchange=()=>{const f=pick.files[0];if(!f)return;pick.value='';if(!/^image\/(png|jpeg|gif)$/.test(f.type)){ $('#hint').textContent='Choose a PNG, JPEG or GIF.';return }setImage(URL.createObjectURL(f))}
$('#clear').onclick=()=>{opacity[active()]=58;setImage(null)}
fade.oninput=()=>{opacity[active()]=fade.value;render()}
$('#copy').onclick=async e=>{const b=e.currentTarget;try{await navigator.clipboard.writeText($('#url').textContent);b.textContent='Copied ✓'}catch{getSelection().selectAllChildren($('#url'));b.textContent='Copy the selected URL manually'}}
render()

let items=[],limit=9
function showPalette(t){
 if(![t.background,t.panel,t.text,t.accent].every(c=>typeof c==='string'&&/^#[a-fA-F0-9]{6}$/.test(c)))throw Error('Unsupported palette')
 custom=t;render();$('#preview').scrollIntoView()
}
function gallery(){
 const q=$('#find').value.trim().toLowerCase()
 const found=items.filter(([t])=>[t.name,t.icon,t.effect].join(' ').toLowerCase().includes(q))
 $('#total').textContent=found.length+' themes'
 $('#catalog').replaceChildren()
 for(const [t,data] of found.slice(0,limit)){
  const el=document.createElement('article')
  el.style.background=t.background;el.style.color=t.text
  const name=document.createElement('strong'),sw=document.createElement('i'),meta=document.createElement('small'),preview=document.createElement('button'),a=document.createElement('a')
  name.textContent=t.name
  sw.style.background='linear-gradient(90deg,'+t.panel+' 40%,'+t.accent+' 40% 80%,'+t.text+' 80%)'
  meta.textContent=t.icon+' · '+t.effect
  preview.textContent='Preview palette';preview.style.color='white';preview.style.background='#191621';preview.onclick=()=>showPalette(t)
  a.href='data:application/octet-stream;base64,'+data;a.download=t.name+'.nevermore';a.textContent='Download theme ↓'
  el.append(name,sw,meta,preview,a);$('#catalog').append(el)
 }
 $('#more').style.display=found.length>limit?'inline-flex':'none'
}
$('#find').oninput=()=>{limit=9;gallery()}
$('#more').onclick=()=>{limit+=12;gallery()}
fetch('themes.json').then(r=>r.json()).then(x=>{items=x;gallery()}).catch(()=>$('#total').textContent='Could not load the collection. Reload to retry.')
async function workspace(file){
 if(file.size>128*1024*1024)throw Error()
 const bytes=new Uint8Array(await file.arrayBuffer()),view=new DataView(bytes.buffer)
 const u16=n=>view.getUint16(n,true),u32=n=>view.getUint32(n,true)
 let end=bytes.length-22
 while(end>=Math.max(0,bytes.length-65557)&&u32(end)!==0x06054b50)end--
 if(end<0||u32(end)!==0x06054b50||u16(end+10)>150)throw Error()
 let pos=u32(end+16)
 for(let i=0;i<u16(end+10);i++){
  if(u32(pos)!==0x02014b50)throw Error()
  const len=u16(pos+28),name=new TextDecoder().decode(bytes.subarray(pos+46,pos+46+len))
  if(name==='workspace.json'){
   const at=u32(pos+42),start=at+30+u16(at+26)+u16(at+28),method=u16(pos+10)
   if(u32(at)!==0x04034b50||u32(pos+24)>1048576||![0,8].includes(method))throw Error()
   let stream=file.slice(start,start+u32(pos+20)).stream()
   if(method===8)stream=stream.pipeThrough(new DecompressionStream('deflate-raw'))
   const reader=stream.getReader(),buf=new Uint8Array(1048576)
   let offset=0
   for(;;){const {done,value}=await reader.read();if(done)break;if(value.length+offset>buf.length){await reader.cancel();throw Error()}buf.set(value,offset);offset+=value.length}
   return JSON.parse(new TextDecoder().decode(buf.subarray(0,offset)))
  }
  pos+=46+len+u16(pos+30)+u16(pos+32)
 }
 throw Error()
}
$('#read').onchange=async e=>{
 try{
  const w=await workspace(e.target.files[0]),p=w.global
  showPalette({name:String(w.name).slice(0,90),panel:p.header,background:p.background,text:p.text,accent:p.accent,effect:p.effect})
  $('#result').textContent='Loaded global colors'
 }catch{$('#result').textContent='Could not read this palette. Try a native .nevermore file in a current browser.'}
}
