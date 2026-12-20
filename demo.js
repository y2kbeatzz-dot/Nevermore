const $=s=>document.querySelector(s), grid=$('.grid'), mode=$('#mode'), pick=$('#pick'), fade=$('#fade'),choose=$('#choose')
const names=['Hierarchy','Project','Inspector','VRChat SDK','Console','Project folders','Workspace'], images=[], opacity=Array(names.length).fill(58)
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
 b.onclick=()=>{theme=i;render()}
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
 snow.hidden=theme!==2
 const [bg,dock,ink]=colors[theme]
 $('#editor').style.background=bg
 $('#editor').style.setProperty('--dock',dock)
 $('#editor').style.setProperty('--ink',ink)
 choices.forEach((b,i)=>{b.disabled=n===panels.length;b.setAttribute('aria-pressed',i===1+(overrides[selected]??-1))})
 $('#motifs small').textContent=n===panels.length?'Select a panel to edit its icon':names[n]+' tab icon'
 tabs.forEach((b,i)=>b.setAttribute('aria-pressed',i===theme))
 $('#editor').style.setProperty('--a',presets[theme][1])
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
