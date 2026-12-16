// Shared materials for the miniature illustrations, celestial clock and field pieces.
const seq=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('')
const paint={
 g:'fff8ca f7cd72 935422 fad189 613110',s:'ffffff d3e3eb 65738b bbd5df 364154',
 r:'fffab3 ffac35 c42816 fa5520 641119',b:'efffff 71e4fa 1755af 639df1 0b285e',
 t:'e1ffee 72ebc3 137977 3bc6a2 0b4446',p:'ffebff c295ff 592ba6 a976e1 271553',
 y:'fffad0 f0de9d a28249 eedab0 745329',l:'fff7a6 9be763 337335 8db253 264214'
}
const swatch=k=>'url(#ink'+k+')'
const gradient=(k,v)=>`<linearGradient id="ink${k}" x1="0" y1="0" x2=".7" y2="1">${v.split(' ').map((c,i)=>`<stop offset="${[0,.22,.54,.7,1][i]}" stop-color="#${c}"/>`).join('')}</linearGradient><radialGradient id="glow${k}"><stop stop-color="#${v.split(' ')[1]}"/><stop offset="1" stop-color="#${v.split(' ')[2]}" stop-opacity="0"/></radialGradient>`
document.body.insertAdjacentHTML('beforeend',`<svg width="0" height="0" style="position:absolute"><defs>
${Object.entries(paint).map(([k,v])=>gradient(k,v)).join('')}
<filter id="brush"><feTurbulence type="fractalNoise" baseFrequency=".12 .25" numOctaves="3" seed="16" result="grain"/><feDisplacementMap in="SourceGraphic" in2="grain" scale="1.5" xChannelSelector="R" yChannelSelector="G"/></filter>
<filter id="oil" x="-10%" y="-10%" width="120%" height="120%"><feTurbulence type="fractalNoise" baseFrequency=".23 .065" numOctaves="4" result="t"/><feDiffuseLighting in="t" surfaceScale="4" diffuseConstant="1.3" lighting-color="#ffecca"><feDistantLight azimuth="235" elevation="38"/></feDiffuseLighting></filter>
<filter id="etch"><feTurbulence baseFrequency=".48" numOctaves="3" stitchTiles="stitch"/></filter>
</defs></svg>`)
function gem(i){
 const k=['g','t','p'][i], v=paint[k].split(' ')
 const pts=[[[12,1],[22,7],[22,18],[12,24],[2,18],[2,7]],[[12,1],[23,21],[12,24],[1,21]],[[12,0],[22,12],[12,25],[2,12]]][i]
 return `<svg class="gem" viewBox="0 0 24 26"><polygon points="${pts.join(' ')}" fill="${swatch(k)}" stroke="#ffeac0" stroke-width="1.4"/>${seq(pts.length,j=>`<path d="M${pts[j]}L${pts[(j+1)%pts.length]} 12 13Z" fill="#${v[[0,2,4,3,1,0][j]]}" opacity=".78"/>`)}<path d="M12 6L17 14 12 19 7 14Z" fill="${swatch(k)}"/><path d="M6 10L12 3 10 9Z" fill="white"/></svg>`
}
const pathArt=(d,c='g',a='')=>`<path d="${d}" fill="${paint[c]?swatch(c):c}" ${a}/>`
const line=(d,c='#ffe8a4',w=1)=>pathArt(d,'none',`stroke="${paint[c]?swatch(c):c}" stroke-width="${w}" stroke-linecap="round"`)
const orb=(x,y,r,c)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${paint[c]?swatch(c):c}"/>`
const ray=(x,y,w,c='#fff5c0')=>pathArt(`M${x} ${y-w}l${w*.24} ${w*.8} ${w*.66} ${w*.2} -${w*.66} ${w*.2} -${w*.24} ${w*.8} -${w*.24} -${w*.8} -${w*.66} -${w*.2} ${w*.66} -${w*.2}Z`,c)
const repeat=(n,shape,x=32,y=32)=>seq(n,i=>`<g transform="rotate(${i*360/n} ${x} ${y})">${shape}</g>`)
function dial(round){
 return `<svg viewBox="0 0 128 128">${orb(64,64,55,'g')+orb(64,64,53,'#211914')}
 ${repeat(60,line('M64 12v4','#e7bd74'),64,64)}
 ${orb(64,64,47,'g')+orb(64,64,45,'#19243b')}
 ${pathArt('M64 19a45 45 0 0 0 0 90Z','#945729')}
 ${repeat(12,pathArt('M64 1l-4 14 4 5 4-5Z','g'),64,64)}
 <g transform="translate(41 44)">${repeat(12,pathArt('M0 -18L-2 -10 0 -7 2 -10Z','#ffe19a'),0,0)+orb(0,0,8,'g')+orb(0,0,6,'#fff1ad')}</g>
 ${pathArt('M90 27a16 16 0 1 0 10 25A17 17 0 0 1 90 27','#f7efd1')+ray(94,39,5)+ray(76,27,2)}
 ${pathArt('M20 62H108A44 44 0 0 1 20 62','#191916')+line('M20 62H108M64 18V62','#d8aa62')+ray(64,60,7)}
 <text x="64" y="84" text-anchor="middle" font-size="26" fill="#ffe6ac">${String(round).padStart(2,'0')}</text>
 <text x="65" y="98" text-anchor="middle" font-size="11" letter-spacing="2" fill="#ffe6ac">回合</text></svg>`
}
const P=pathArt,L=line,O=orb,R=ray
const shield=P('M11 14Q22 15 32 6Q42 14 53 14Q55 46 32 58Q10 47 11 14','g')+P('M16 18L32 11 48 18Q49 41 32 52Q15 42 16 18','b')+P('M32 11L32 52Q16 39 16 18Z','#131c3b88')+R(32,29,16,'g')+R(32,29,8)
const feather=P('M9 55Q21 46 17 35Q21 20 29 17L26 26Q32 10 57 6L53 19 39 28 51 24Q46 39 28 41L36 42 20 46Z','t')+L('M7 58Q28 32 52 12M25 36L25 28M26 37L40 32','#ffedb0',2)
const blade=P('M9 50L45 14 59 5 53 20 16 55Z','s')+P('M13 51L59 5 51 20Z','#516482')+L('M17 45L54 10','#fdf6d8',2)+P('M5 53L16 42 22 49 11 60ZM6 32L31 56 32 48 16 32Z','g')+O(19,44,4,'r')+R(47,15,8)
const leaf=P('M15 45Q4 26 10 14Q23 19 23 37Q22 13 42 5Q46 19 31 31Q46 19 55 25Q46 42 31 41Q43 41 47 50Q33 56 24 46Z','l')+L('M15 58L38 13M21 45L13 22M23 41L47 28M24 44L39 48','#fff795',1.6)
const eye=P('M3 33Q30 1 61 31Q30 63 3 33','g')+P('M7 33Q30 9 57 31Q30 55 7 33','#120d21')+O(32,32,13,'p')+O(32,32,7,'#211031')+R(33,31,10)+R(15,19,6)+R(48,45,5)
const bottle=(k,shape=0)=>`<g transform="rotate(${shape?-17:17} 32 32)">`+P('M24 4H40L37 18H27Z','y')+P(shape?'M24 13H40L39 24L53 47Q56 58 45 58H19Q8 58 11 47L25 24Z':'M24 12H40L39 21C67 36 48 59 32 59S-3 36 25 21Z','#242324','stroke="#e3bb83" stroke-width="2"')+P(shape?'M21 34Q34 37 42 31L51 50Q53 55 44 55H20Q10 55 21 34':'M14 35Q22 30 30 34T50 32Q55 54 32 56Q13 54 14 35',k)+L('M21 30Q14 36 18 45M22 12H42M25 18H39','#fff8c7',3)+O(35,45,2,'#ffffcd')+O(29,40,1,'#fff')+R(41,23,6)+'</g>'
const symbols={
 strike:['s',blade],guard:['b',shield],transference:['p',eye],
 waterDragon:['b',P('M4 43Q15 60 36 47Q46 36 33 33Q19 35 10 27L22 28 12 20Q13 9 38 14L33 6 55 16 49 23Q69 45 38 55Q18 61 4 43','b')+P('M9 19L31 16 42 19 25 21 15 25ZM29 53Q60 42 40 25Q69 39 44 50Z','t')+L('M15 18Q40 7 53 28M38 49Q57 39 42 30','#dbffff',2)+O(25,17,2,'white')+P('M8 28L2 36 25 30','s')],
 lightning:['p',L('M57 14L43 26 50 31 30 42 28 52M8 33L21 25 18 14 26 3','#c8a0ff',2)+P('M39 3L11 35 27 33 14 62 53 24 34 27 49 4','p')+P('M42 5L18 32 33 30 21 54 46 27 30 29','#f3f8ff')+R(30,31,10)],
 cleave:['r',L('M9 56L46 9','g',6)+P('M32 9Q44 24 59 24Q55 42 36 41L33 28 22 19Z','s')+L('M37 40Q55 39 59 24','#ffe9bd',3)+L('M9 42Q22 54 54 42','#fa7835',3)],
 bowShot:['y',L('M8 12Q37 3 34 27Q63 23 53 55','g',5)+L('M8 12L14 49 53 55M9 55L54 9','#fff3c1',1.6)+P('M55 7L48 25 44 17 36 14M8 56L12 43 20 45 22 52','s')],
 pitchArrow:['r',P('M15 45Q21 29 36 22L31 12 59 4 50 34 44 26Z','r')+L('M6 59L53 12','#fff8ac',3)+R(44,21,11)],
 ironSeal:['p',repeat(8,P('M32 4L27 13 32 22 37 13Z','g'))+O(32,32,21,'g')+O(32,32,18,'r')+P('M32 13L44 32 32 51 20 32Z','g')+R(32,32,12,'p')],
 chalkLine:['g',L('M32 5L57 48H7ZM4 32H60M32 10V57','#ffdd8b',3)+R(32,31,14)],
 dash:['t',feather],disengage:['l',L('M9 24L52 8M6 42L43 28M11 55L37 45','#bffa9a',2)+P('M56 6L19 35 35 36 9 59 52 30 36 29Z','l')],
 shove:['r',P('M7 48L8 30 20 24 19 13 27 9 34 12 40 10 54 19 56 32 47 43 32 46 20 57Z','r')+L('M15 32L31 22 45 30M26 13L35 22 29 28M38 15L47 23 41 28M15 43L25 38','#ffde91',3)],
 jump:['b',L('M6 48Q25 -20 55 33','#96f4ff',4)+P('M57 44L36 28 49 27 54 14Z','s')+L('M3 53Q16 47 27 51M15 57L24 56','#defdff',2)],
 inspect:['t',L('M36 36L56 56','g',8)+O(26,26,21,'g')+O(26,26,17,'t')+O(26,26,10,'#12343b')+R(19,19,10)],
 lantern:['g',L('M22 17Q32 -6 42 17','#fcd994',3)+P('M12 22L32 11 52 22 47 50 52 55H12L17 50Z','g')+P('M17 24H47L42 48H22Z','#512414')+O(32,37,21,'url(#glowr)')+P('M32 45Q19 41 33 26Q31 34 37 31Q45 42 32 45','#fffaa8')+L('M24 24L27 49M40 24L37 49','#da9f44',2)],
 ring:['g',O(30,37,20,'g')+O(30,37,14,'#191116')+P('M17 14L26 5 42 7 49 19 31 32Z','g')+P('M23 15L32 8 43 16 32 26Z','b')+R(37,12,10)],
 armor:['s',P('M21 7Q32 20 43 7L59 17 53 29 47 25 46 51 32 58 18 51 17 25 9 29 4 16Z','s')+P('M21 17L32 24 43 17 42 48 32 54 22 48Z','b')+R(32,32,14,'g')],
 bell:['p',O(33,11,7,'g')+O(32,52,6,'g')+P('M7 50Q17 44 17 27Q32 -3 47 27Q47 44 57 50Z','g')+L('M10 50H54M23 22L20 38','#ffeb99',3)+R(41,27,6)],
 saltStaff:['t',L('M10 57L48 10','g',6)+P('M29 18L45 5 58 12 45 35Z','s')+L('M29 12L51 27M25 19L45 34M21 26L39 40','#ebd39a',3)],
 bolas:['s',L('M11 39Q6 3 33 10T49 45L11 39','#dfb473',3)+O(14,40,11,'s')+O(48,46,11,'s')+O(36,14,9,'s')],
 pouch:['y',P('M17 6L32 11 48 6 41 21Q66 55 33 57Q-1 57 23 21Z','y')+L('M20 20L44 22M23 25L42 18','#5c2714',4)+R(32,40,10,'g')],
 ale:['g',L('M41 21Q70 25 42 45','g',6)+P('M10 16H44V55H10Z','g')+L('M12 28H42M12 47H42','#703512',4)+O(18,16,9,'y')+O(30,13,9,'y')+O(40,17,7,'y')],
 flint:['r',P('M6 49L15 24 37 18 51 35 36 54Z','s')+P('M15 24L38 33 36 54 6 49Z','#3d3540')+R(41,20,16)+R(53,9,6)],
 vial:['l',leaf],quicklime:['y',bottle('s',1)],pitchFlask:['r',bottle('r')],lustralWash:['b',bottle('b',1)],
 heal:['l',O(32,32,23,'url(#glowl)')+P('M25 7H39V25H57V39H39V57H25V39H7V25H25Z','l')+R(33,31,12)],
 frost:['b',repeat(6,L('M32 5V32M23 11L32 19 41 11','#a8efff',3))+R(32,32,13)],
 bloom:['p',repeat(7,P('M32 4Q13 21 32 36Q49 18 32 4','p'))+O(32,32,9,'g')+R(32,32,8)],
 scroll:['y',P('M7 46L27 6 57 15 38 56Z','y')+L('M24 8L56 17M7 46L38 56','g',7)+L('M24 21L43 27M21 27L40 33M18 33L31 37','#673c26',2)],
 elixir:['r',bottle('r',1)],venom:['p',bottle('p')],tonic:['t',bottle('t',1)]
}
function art(id){
 if(id==='fireball')return '<img class="art" alt="火球" src="style_samples/fireball_style1c_speed_oil.png">'
 const [k,shape]=symbols[id]
 return `<svg class="art" style="isolation:isolate" viewBox="0 0 64 64" aria-hidden="true"><rect width="64" height="64" fill="#140f11"/>
 <circle cx="31" cy="31" r="40" fill="url(#glow${k})" opacity=".53"/>
 <g filter="url(#brush)">${seq(13,i=>L(`M${(i*17)%64} ${(37*i)%64}l${5+i} -${3+i}`,paint[k].split(' ')[1].replace(/^/,'#')+'55',i%3+.4))}${shape}</g>
 <rect width="64" height="64" filter="url(#oil)" opacity=".47" style="mix-blend-mode:overlay"/>
 <rect width="64" height="64" filter="url(#etch)" opacity=".28" style="mix-blend-mode:soft-light"/>
 ${seq(14,i=>O(i*27%62,i*39%61,i%3*.48,'#fff2c182'))}</svg>`
}