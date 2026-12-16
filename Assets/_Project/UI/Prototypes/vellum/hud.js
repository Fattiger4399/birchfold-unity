const $=id=>document.getElementById(id)
const classes=Object.values(CLASSES)
const positions=[[822,624],[731,428],[1146,510],[1360,376],[1428,642]]
const extras=[
 ['bloom','静夜花','Night Bloom','安抚受惊的村民，让他们停下脚步。'],
 ['scroll','旧约残卷','Old Covenant','唤起旧日誓约，为同行者施加一层护盾。']
].map(([icon,name,en,desc])=>({icon,name,en,desc,action:'secondary'}))
const tactics=[
 ...TACTICAL_SKILLS.map(s=>({...s,painting:({'tac.guard':'Act_Guard','tac.dash':'Act_Dash'})[s.id]})),
 {painting:'Act_Interact',name:'调查拨灯',en:'Interact',action:'secondary',desc:'拨亮风灯，查看近处的线索。'},
 {painting:'Act_Hide',name:'匿影潜行',en:'Hide',action:'secondary',desc:'借阴影隐藏行踪。'}
]
const satchel=[
 ['Item_HerbPoultice','止血草药敷包','Herb Poultice',3,'敷在伤口上，帮助止血。'],
 ['Item_ManaPhial','星蓝法力药瓶','Mana Phial',2,'饮下星蓝药液，恢复法力。'],
 ['Item_LanternOil','琥珀火油瓶','Lantern Oil',2,'为风灯补充燃油。'],
 ['Item_PurifyingSalt','解秽圣盐袋','Purifying Salt',2,'撒下圣盐，清除污秽。'],
 ['Item_IronCaltrops','铁蒺藜','Iron Caltrops',1,'阻碍敌人移动。'],
 ['Item_AntidoteTonic','清毒草剂瓶','Antidote Tonic',3,'饮下草剂，缓解中毒。']
].map(([painting,name,en,qty,desc])=>({painting,name,en,qty,desc,action:'secondary'}))
const skillIds=new Set(classes.flatMap(c=>c.skills.map(s=>s.id)))
function actionArt(s){
 const id=skillIds.has(s.id)?s.id:s.painting
 if(!id)return art(s.icon)
 const folder=id.startsWith('Item_')?'Items':'Skills'
 return `<img class="art" alt="${s.name}" src="../Textures/Icons/${folder}/${id}.png">`
}
$('stage').addEventListener('error',e=>{
 const img=e.target
 if(img.matches('img.art')){
  const label=document.createElement('span')
  label.className='art missing'
  label.textContent=img.alt
  img.replaceWith(label)
 }
},true)
const buffs=[
 {name:'风灯庇护',icon:'lantern',desc:'风灯照亮周围地面，守护范围内的同行者。'},
 {name:'誓约护盾',icon:'guard',desc:'护盾可吸收 12 点伤害。'},
 {name:'轻步',icon:'dash',desc:'下一次移动不会触发借机挥砍。'}
]
let roster,subject=0,target=2,turn=0,round=3,selected,pinned=true,filter=0,rift=false,mode=1,timeout
const order=[0,1,2,4,3]
const fire=classes[0].skills[2]
const pct=(n,m)=>`style="--n:${100*n/m}%"`
const bars=u=>`<span class="mini"><i ${pct(u.hp,u.maxHp)}></i><i ${pct(u.mp,u.maxMp)}></i></span>`
function portrait(i){
 if(i===0)return `<span class="heroPic" style="background-image:url('${roster[0].portrait}')"></span>`
 return `<img draggable="false" alt="" src="${roster[i].portrait}" ${i===3?'style="filter:sepia(.56) hue-rotate(237deg) saturate(2.6) brightness(.86)"':''}>`
}
function board(){
 const badge=i=>`<button data-unit="${i}" aria-label="${roster[i].name}" class="medal ${order[turn]===i?'active':''}">${portrait(i)}</button>`
 $('order').innerHTML=`<div class="wing"><label>快段<small>FAST</small></label>${order.slice(0,3).map(badge).join('')}</div><div class="orrery">${dial(round)}</div><div class="wing slow"><label>慢段<small>SLOW</small></label>${order.slice(3).map(badge).join('')}</div>`
 const row=i=>{
  const u=roster[i]
  return `<button class="unit ${i===subject||i===target?'chosen':''}" data-unit="${i}" title="${u.intent||u.en}"><span class="medal">${portrait(i)}</span><span><span class="name">${u.name} <small>${u.hp}/${u.maxHp}</small></span>${bars(u)}</span></button>`
 }
 $('party').innerHTML=row(0)+row(1)
 $('enemies').innerHTML=row(2)+row(3)+row(4)
 $('actors').innerHTML=positions.map(([x,y],i)=>`<button aria-label="${roster[i].name}" data-unit="${i}" style="left:${x}px;top:${y}px" class="${i===target?'chosen':''}">${bars(roster[i])}${piece(i,i===subject||i===target,classes.indexOf(roster[0]))}</button>`).join('')
 $('map').innerHTML=atlas(rift,target)
 aim(selected)
}
function aim(skill){
 const hint=skill.reactions?.find(x=>x==='暗紫爆燃')||skill.reactions?.[0]||skill.traj||'随身物品'
 $('forecast').innerHTML=`<i>✧</i> ${roster[target].name} <i>·</i> ${skill.hit?'命中 <b>'+skill.hit+'%</b>':skill.name} <i>✦</i> <em>${hint}</em> <i>✧</i>`
 $('path').innerHTML=trajectory(positions[subject],positions[target],({water:'#83ddff',shadow:'#d79aff',lightning:'#c6b4ff'})[skill.el]||'#ff942f')
}
function hero(){
 const u=roster[subject],s=u.stats
 $('hero').innerHTML=`<div id="char"><h2>${u.name}</h2><strong>${u.en}</strong>
 <div id="stats">${[['力量',s.STR],['法强',s.MAG],['敏捷',s.AGI],['先攻',s.INIT]].map(([n,v])=>`<span>${n}<b>${v}</b></span>`).join('')}</div>
 <button id="passive">✦　${u.passive.name}　✦</button>
 <div id="jewels">${['主','副','反'].map((v,i)=>`<span>${gem(i)}${v}</span>`).join('')}</div>
 <div id="move">移动力　<b>${u.move} / ${u.maxMove} m</b><i ${pct(u.move,u.maxMove)}></i></div></div>
 <div id="face" class="medal">${portrait(subject)}</div>
 ${u.gear.map((g,i)=>{let a=(i-2)*.67;return `<button class="gear" style="left:${353+97*Math.sin(a)}px;top:${125-90*Math.cos(a)}px" aria-label="${g.name}">${art(g.icon)}</button>`}).join('')}
 <div id="pools"><div class="track" ${pct(u.hp,u.maxHp)}>${u.hp} / ${u.maxHp}　<span><svg viewBox="0 0 14 16" width="12" height="13" style="vertical-align:-2px"><path fill="#ffe09d" d="M7 0L13 3V8Q13 12 7 16Q1 12 1 8V3Z"/><path fill="#9c5c32" d="M7 2V14Q11 11 11 8V4Z"/></svg> +12</span></div><div class="track" ${pct(u.mp,u.maxMp)}>${u.mp} / ${u.maxMp}</div></div>`
 bindTip($('passive'),{...u.passive,icon:u.gear[0].icon,en:'Passive',slot:'职业被动'})
 document.querySelectorAll('.gear').forEach((b,i)=>bindTip(b,u.gear[i]))
 $('status').innerHTML=buffs.map(s=>`<button>${art(s.icon)}${s.name}</button>`).join('<i>✦</i>')
 Array.from($('status').children).filter(e=>e.tagName==='BUTTON').forEach((b,i)=>bindTip(b,{...buffs[i],slot:'当前状态',en:'Status'}))
}
function tip(s){
 $('tip').hidden=!s
 if(!s)return
 const isFire=s.icon==='fireball'
 const details=s.slot||`<span>${gem(s.action==='primary'?0:1)}${s.action==='primary'?'主':'副'}行动</span>${s.mp?'<i>✧</i><b>'+s.mp+' MP</b>':''}${s.range?'<i>✧</i>'+s.range+' m':''}${s.qty?' <i>✧</i> 持有 '+s.qty:''}`
 const desc=isFire?'越过矮障，引燃落点的麦茬并施加灼烧。<br>击中暗紫污液时，引爆相连的整片紫水。':s.desc
 $('tip').innerHTML=`<div class="heading">${actionArt(s)}<div><h2 style="font-size:${s.name.length>6?21:27}px">${s.name}</h2><strong>${s.en||s.slot||'Inventory'}</strong></div></div><div class="cost">${details}</div><p>${desc}</p><footer>${(isFire?['引燃麦茬','暗紫爆燃','灼烧']:s.reactions||[]).map(r=>'<span><i>✦</i> '+r+'</span>').join('')}</footer>`
}
function restore(){tip(pinned?fire:null);aim(selected)}
function bindTip(button,s,isAction=false){
 const show=()=>{tip(s);if(isAction)aim(s)}
 button.onmouseenter=show
 button.onmouseleave=restore
 button.onfocus=e=>{if(e.target.matches(':focus-visible'))show()}
 button.onblur=restore
 if(!isAction)button.onclick=show
}
function skills(){
 const u=roster[subject],all=classes.flatMap(c=>c.skills)
 const pool=all.filter(s=>!u.skills.some(x=>x.icon===s.icon))
 const groups=[[...u.skills,...pool.slice(0,6),null,null],[...tactics,null],[...pool.slice(6,12),...extras,null],[...satchel,null,null,null]]
 $('slots').innerHTML=groups.map((g,j)=>`<div class="group" aria-label="${['职业','战术','秘法','行囊'][j]}">${g.map((s,i)=>s?`<button data-index="${i}" aria-label="${s.name}" class="slot ${s===selected?'selected':''}">${actionArt(s)}${s.qty?'<small>'+s.qty+'</small>':''}</button>`:'<span class="slot empty">✧</span>').join('')}</div>`).join('<i class="sep">✦</i>')
 document.querySelectorAll('.group').forEach((el,j)=>el.querySelectorAll('button').forEach(b=>{
  const s=groups[j][b.dataset.index]
  bindTip(b,s,true)
  b.onclick=()=>{
   selected=s
   document.querySelectorAll('.slot.selected').forEach(n=>n.classList.remove('selected'))
   b.classList.add('selected');aim(s);tip(s)
  }
 }))
 applyFilter()
}
function applyFilter(){
 document.querySelectorAll('.group').forEach((g,i)=>{
  const muted=filter!==0&&filter!==i+1&&i!==3
  g.classList.toggle('muted',muted);g.inert=muted
 })
}
function inspect(i){
 subject=i
 selected=roster[i].skills[i===0&&roster[i]===classes[0]?2:0]
 board();hero();skills();restore()
}
function choose(id,fn){
 const controls=Array.from($(id).children)
 controls.forEach((b,i)=>b.onclick=()=>{
  controls.forEach(c=>c.classList.toggle('on',c===b))
  fn(i,b)
 })
}
choose('theme',i=>$('stage').classList.toggle('a3',!!i))
choose('classes',i=>{roster=[classes[i],SPIRIT_ALLY,...ENEMIES];turn=0;inspect(0)})
choose('font',(_,b)=>$('stage').style.setProperty('--heading','"'+b.textContent+'"'))
choose('tabs',i=>{filter=i;applyFilter()})
choose('size',i=>{mode=i?4/3:1;fit();notify(i?'2560 × 1440':'1920 × 1080')})
$('pin').onclick=()=>{pinned=!pinned;$('pin').setAttribute('aria-pressed',pinned);restore()}
$('scene').onclick=()=>{
 rift=!rift;$('stage').classList.toggle('rift',rift)
 $('scene').textContent=(rift?'裂隙幽谷':'桦坡村')+'　⇄';board()
}
$('stage').addEventListener('click',e=>{
 const b=e.target.closest('[data-unit]')
 if(!b)return
 const i=Number(b.dataset.unit)
 if(i<2)inspect(i)
 else{target=i;board()}
})
function notify(message){
 clearTimeout(timeout);$('notice').textContent=message
 timeout=setTimeout(()=>$('notice').textContent='',1450)
}
$('end').onclick=()=>{
 turn=(turn+1)%order.length
 if(!turn)round++
 const i=order[turn]
 if(i<2)inspect(i);else board()
 notify('第 '+round+' 回合　✦　'+roster[i].name+' 行动')
}
window.addEventListener('keydown',e=>{
 if(e.code==='Space'&&!e.repeat){e.preventDefault();$('end').click()}
 if(e.key==='Escape'){pinned=false;$('pin').setAttribute('aria-pressed',false);restore()}
 if(/^[1-4]$/.test(e.key)&&filter<=1)document.querySelectorAll('.slot')[Number(e.key)-1].click()
})
function fit(){
 const scale=Math.min(innerWidth/1920,innerHeight/1080)
 $('stage').style.zoom=mode
 $('stage').style.transform=`translate(-50%,-50%) scale(${scale/mode})`
}
window.addEventListener('resize',fit)
fit();$('classes').firstElementChild.click()
