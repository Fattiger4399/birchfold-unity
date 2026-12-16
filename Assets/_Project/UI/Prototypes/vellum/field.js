function atlas(rift,target){
 const river='M310 -6C252 30 331 55 293 92S248 145 306 201'
 const hill=seq(13,i=>L(`M-8 ${i*6+7}Q30 ${12+i*6} 53 ${26+i*6}T133 ${15+i*5}T242 ${i*5-10}T382 ${i*7+12}`,'#97703175',.75))
 const farm=seq(4,i=>`<g transform="translate(${44+i*43} ${134+i%2*9}) rotate(-14)"><rect width="39" height="32" fill="#cd9f42" opacity=".45"/>${seq(9,j=>L(`M${j*4} 0l2 32`,'#af7f35',1))}</g>`)
 const huts=seq(12,i=>`<g transform="translate(${52+i*17} ${94+Math.sin(i*4)*25}) rotate(${i%2*34-15})">${P('M-6 0L0 -6 6 0V8H-6Z','#95603e')+L('M-7 0L0 -7 7 0M0 -7V7','#54391e',1.4)}</g>`)
 const dots=[[139,109],[120,88],[207,89],[222,63],[243,105]]
 return `<svg viewBox="0 0 362 192" preserveAspectRatio="none"><defs><radialGradient id="fade"><stop offset=".8" stop-color="white"/><stop offset="1" stop-color="black"/></radialGradient><mask id="edge"><ellipse cx="181" cy="101" rx="218" ry="102" fill="url(#fade)"/></mask></defs>
 <g mask="url(#edge)">${hill+farm+L(river,'#436d74',12)+L(river,'#90b7b4',9)+L(river,'#d1dfc5',2)}
 ${L('M-8 121Q54 86 116 107T249 102L370 63M159 103Q190 64 178 26','#ac804c',5)}
 ${L('M-8 121Q54 86 116 107T249 102L370 63M159 103Q190 64 178 26','#f7d99e',3)+huts}
 ${seq(65,i=>`<g transform="translate(${(i*37)%260+6} ${(i*13)%46+27}) scale(${.5+i%4*.1})">${P('M0 -8L-5 1H-3L-7 7H6L3 2H5Z','#656f42')+L('M0 0V10','#3c4725')}</g>`)}
 ${seq(6,i=>P(`M${208+i*6} 75l${i*3-5} -${20+i%3*8} 7 26Z`,'#593858aa'))}
 </g><g fill="#543d22" font-size="13"><text x="75" y="151">麦 田</text><text x="222" y="33">裂 岩</text><text x="309" y="118" transform="rotate(-18 309 118)">东 溪</text></g>
 <g transform="translate(38 55)">${O(0,0,19,'none').replace('/>',' stroke="#715122"/>')+repeat(4,P('M0 -28L5 0H-5Z','#473420')+P('M0 -23V0H-4Z','#bb914e'),0,0)+O(0,0,4,'g')}</g>
 ${dots.map(([x,y],i)=>O(x,y,i===target?9:6,'#422717')+O(x,y,i===target?7:4,'#fff4c3')+O(x,y,i===target?5:3,['#067275','#298075','#b32016','#8d1d45','#ad8335'][i])).join('')}
 </svg><h3>${rift?'裂隙幽谷':'桦坡村'}　<strong>${rift?'RIFT HOLLOW':'BIRCHFOLD'}</strong></h3>`
}
// Illustrated counters share the portrait palette and cast elliptical ground shadows.
function piece(i,active,job){
 const k=[['t','r','l','y'][job],'t','r','p','l'][i], edge=['#ffe193','#98e4ef','#ff8472','#db93ff','#dfc997'][i]
 const robe=[['#183639','#6b2421','#2a402a','#483645'][job],'#719592','#77332a','#402855','#606136'][i]
 const head=[
 P('M30 32L34 13 47 3 59 9 65 27 53 33Z','t')+P('M43 27L51 10 59 16 61 30Z','#171417')+L('M53 21L59 20','#ffc465',2),
 P('M40 33L35 12 45 3 58 9 61 29Z','s')+L('M39 17L24 9 24 1M29 11L16 9M55 17L69 9 71 0M64 12L80 7','#b5f4d8',3),
 O(46,24,10,'#432622')+P('M14 25L34 14 39 5 59 8 65 15 81 23 53 19Z','y')+L('M17 25Q42 14 79 23','#e8c789',2),
 P('M31 31L33 14 48 4 63 15 68 32Z','p')+O(43,22,10,'#160e26')+O(39,21,2,'#fccaff')+O(46,22,2,'#fccaff')+O(40,30,6,'p'),
 O(49,19,12,'y')+O(59,8,7,'y')+P('M34 18Q51 -6 64 24L57 37 53 20Z','#83482b')
 ][i]
 const features=[
 P('M45 24L51 14 60 20 62 25 58 26 60 35 53 41 48 32 43 30Z','y')+P('M48 21L58 23 54 25Z','#301e13')+L('M44 29L49 36M52 32L55 39M55 29L57 34M34 29L43 17 51 11','#fff3b6',1.2),
 P('M40 16L55 14 53 28 47 34 41 26Z','#133b3c')+L('M41 20L45 22M50 22L54 19M47 25V29M37 18L29 3M61 9L60 2','#cefff4',1.7)+R(47,12,5,'#e6fff6'),
 P('M34 24L51 22 54 33 46 40 40 36 37 29 33 29Z','#3e231c')+P('M33 25L46 24 40 30 35 30Z','#a96546')+L('M31 17L61 14M38 31L40 35M46 31L45 37','#dbab69',1.4)+O(39,25,1.5,'#ffe5a4'),
 L('M54 12L64 24M45 9L32 15M64 29Q78 16 72 11M60 28Q73 21 76 24','#dbb6ff',1.3)+O(67,18,4,'p')+O(72,9,2,'p'),
 P('M37 19L50 20 47 27 43 33 36 27Z','#d9aa75')+L('M38 21L42 22M50 17L49 27','#60361f',1.3)+L('M39 12L53 15M54 18L56 28','#ffd98c',1.5)
 ][i]
 const prop=[L('M74 21L72 83','#cbad73',3)+O(74,42,24,'url(#glowg)')+P('M67 37L74 32 81 37 79 51H69Z','g')+O(74,43,5,'#fff9b4'),
 O(70,38,21,'url(#glowt)')+R(71,39,9,'#d1ffff'),
 L('M21 76L11 13','#ae8042',4)+P('M11 13Q11 -8 43 -3Q22 -3 14 24Z','s'),
 O(23,46,25,'url(#glowp)')+O(23,46,10,'p')+O(21,44,5,'#ebc2ff'),
 P('M54 42L72 40 76 62 65 68 51 60Z','y')+L('M60 52L65 25M60 47L79 24','#526335',4)][i]
 return `<svg viewBox="0 0 96 98">
 <ellipse cx="48" cy="88" rx="42" ry="10" fill="#080705a8"/>
 <ellipse cx="48" cy="85" rx="40" ry="11" fill="${robe}99" stroke="${active?'#ffe19b':edge}" stroke-width="${active?3:1.5}"/>
 ${active?'<ellipse cx="48" cy="85" rx="51" ry="16" stroke="#ffdd95" fill="none" stroke-width="1.3" stroke-dasharray="38 4 4 4"/>':''}
 ${L('M38 60L34 84H27M54 60L57 83H66','#231c12',8)}
 ${P('M29 32L42 22 61 27 72 47 61 55 73 77 45 72 18 83 26 53 15 48Z',robe,'stroke="#241910" stroke-width="2"')}
 ${P('M30 31L47 22 60 28 34 48 17 53ZM32 41L55 36 40 58 21 76Z',k)}
 ${L('M26 33L47 43 62 30M48 45L41 69 21 80M58 44L68 73 53 69',edge,1.7)+L('M33 54L59 51','#6d4827',5)+O(46,53,4,'g')+P('M26 42L32 52 25 73 35 64 31 68 42 53 49 57 45 72 53 63 59 72 55 54 61 51 63 68 68 73 58 36Z','#120f153f')
 +L('M30 37L33 47 27 67M38 56L32 66M54 58L57 66M51 42L54 49M23 76L40 68M39 83L32 81M56 78L59 79',edge,1)
 +P(i===0||i===1?'M52 36L65 32 69 41 75 39 76 46 63 51 53 46Z':'M32 34L25 31 18 43 13 41 13 48 23 53 36 44Z',k)
 +L(i<2?'M58 35L65 45 73 43':'M30 34L22 46 15 44',edge,1.8)
 +O(i<2?72:16,44,4,'y')+head+features+prop+R(46,53,4)}
 <path d="M27 30L47 18L65 31L63 50L72 73L47 70L20 80L26 50Z" filter="url(#etch)" opacity=".22" style="mix-blend-mode:overlay" clip-path="polygon(35% 27%,55% 24%,70% 48%,73% 78%,24% 79%,26% 43%)"/>
 </svg>`
}
function trajectory([x,y],[a,b],color){
 const d=`M${x} ${y-56} Q${(x+a)/2} ${Math.max(168,Math.min(y,b)-330)} ${a} ${b-50}`
 return `<defs><radialGradient id="area"><stop stop-color="${color}" stop-opacity=".05"/><stop offset=".8" stop-color="${color}" stop-opacity=".26"/><stop offset="1" stop-color="${color}" stop-opacity=".48"/></radialGradient></defs>
 <g transform="translate(${a} ${b-12}) scale(1 .36)">
 <circle r="117" fill="url(#area)" stroke="${color}" stroke-width="2"/>
 <circle r="128" stroke="#ffeaba" stroke-width="2" fill="none" stroke-dasharray="2 9"/>
 ${repeat(8,P('M0 -135L6 -116 0 -99 -6 -116Z','#ffdf8a'),0,0)}
 </g>
 ${L(d,'#37270d77',5)}<path d="${d}" stroke="#ffdf87" stroke-width="3" stroke-dasharray="9 9" fill="none" stroke-linecap="round" style="filter:drop-shadow(0 0 4px #ffba41)"/>
 ${seq(3,i=>{let t=(i+1)/4;return R(x+(a-x)*t,(y-56)*(1-t)**2+2*t*(1-t)*(Math.max(168,Math.min(y,b)-330))+(b-50)*t*t,7)})}`
}