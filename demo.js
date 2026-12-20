const $=s=>document.querySelector(s), grid=$('.grid'), mode=$('#mode'), pick=$('#pick'), fade=$('#fade'),choose=$('#choose')
const names=['Hierarchy','Project','Inspector','Workspace'], images=[], opacity=[58,58,58,58]
let selected=0,theme=0
const presets=[['Nocturne','#cbaaff',0],['Velvet Funeral','#ffa2b6',90],['Winter Eclipse','#98dcff',-58]]
const tabs=presets.map(([name,color],i)=>{
 const b=document.createElement('button')
 b.innerHTML='<i class="sw" style="--c:'+color+'"></i>'+name
 b.onclick=()=>{theme=i;render()}
 $('#themes').append(b);return b
})
const panels=[['▾ Chapel','   ◇ Main Camera','   ✧ Moonlight','   ◇ Cathedral','   ◇ Pines'],['▾ Assets','   ▰ Materials','   ▰ Prefabs','   ▰ Textures','   ▰ Scenes'],['☑ Cathedral','▾ Transform','◇ Position','◇ Rotation','◇ Scale']].map((items,i)=>{
 const b=document.createElement('button')
 b.className='panel'
 b.innerHTML='<i class="art"></i><strong>'+names[i]+'</strong>'+items.map(x=>'<span>'+x+'</span>').join('')+'<b></b>'
 b.onclick=()=>{selected=i;mode.selectedIndex=0;render()}
 grid.append(b);return b
})
function active(){return mode.selectedIndex?3:selected}
function render(){
 const n=active()
 tabs.forEach((b,i)=>b.setAttribute('aria-pressed',i===theme))
 $('#editor').style.setProperty('--a',presets[theme][1])
 ;[...panels,grid].forEach((b,i)=>{
 const art=i===3?$('#shared'):b.querySelector('i')
 art.hidden=(n===3)!==(i===3)
 art.style.backgroundImage='url("'+(images[i]||'moon.webp')+'")'
 art.style.opacity=opacity[i]/100
 art.style.filter=images[i]?'none':'hue-rotate('+(presets[theme][2]+[0,-36,70,0][i])+'deg)'
 art.style.backgroundPosition=images[i]?'center':['79% 45%','64% 100%','98% 50%','center'][i]
 art.style.backgroundSize=images[i]||i===3?'cover':i===1?'auto 145%':'auto 120%'
 if(i<3){
 b.setAttribute('aria-pressed',n===i)
 b.querySelector('b').textContent=n===i?'✓ Selected':n===3?'Separate':'+ Select'
 }
 })
 fade.value=opacity[n]
 choose.textContent='↑ '+names[n]+' image'
 $('#hint').textContent=n===3?'One image spans all three panels. Select a panel to return to Independent.':'Select a panel, then choose an image for it. Switch to Auto-cut to try one wallpaper across all three.'
}
mode.onchange=render
choose.onkeydown=e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();pick.click()}}
function setImage(url){const n=active();if(images[n])URL.revokeObjectURL(images[n]);images[n]=url;render()}
pick.onchange=()=>{const f=pick.files[0];if(!f)return;pick.value='';if(!/^image\/(png|jpeg|gif)$/.test(f.type)){ $('#hint').textContent='Choose a PNG, JPEG or GIF.';return }setImage(URL.createObjectURL(f))}
$('#clear').onclick=()=>{opacity[active()]=58;setImage(null)}
fade.oninput=()=>{opacity[active()]=fade.value;render()}
$('#copy').onclick=async e=>{const b=e.currentTarget;try{await navigator.clipboard.writeText($('#url').textContent);b.textContent='Copied ✓'}catch{getSelection().selectAllChildren($('#url'));b.textContent='Copy the selected URL manually'}}
render()
