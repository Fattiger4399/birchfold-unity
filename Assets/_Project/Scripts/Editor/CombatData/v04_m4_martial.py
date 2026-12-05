from compile_v04_m4 import *

def onimusha(s):
    state('mana_collapse','灵体枯竭',flags=['dying','noCleanse'],duration=None)
    masks={
        'oni':('豪鬼假面',dict(MELEE_ACCURACY='strength',SHADOW_DEFENSE='strength',**group('SLASH_DAMAGE PIERCE_DAMAGE BLUNT_DAMAGE','.5*strength'))),
        'fox':('灵狐假面',{**group(DODGE,'strength'),'MELEE_ACCURACY':'.5*strength'}),
        'ghost':('幽灵假面',dict(MP_TICK='2*strength',HP_TICK_BLOCK=1,MAX_MP_PCT='10*Q',MP_PER_DAMAGE=2)),
        'stellar':('星空假面',dict(MAGIC_EVADE='strength',MAGIC_ACCURACY='strength',MP_TICK='.5*strength'))}
    for key,(title,attributes) in masks.items():
        mask=key+'_mask'
        effects=[] if key=='ghost' else [trigger('on:roundStart',[
            conditional(remove(mask),'self.mp < SL'),conditional(op('loseResource',target='self',resource='mp',amount='SL'),has(mask,'self'))])]
        state(mask,title,attributes,triggers=effects,duration=None,formGroup='mask',appearance=key)
        if key=='ghost':R['statuses'][sid(mask)].update(flags=['manaLife'],depletedStatus=sid('mana_collapse'))
        s.add(title,mask,[permanent(mask)],side='self',kind='magic',element='shadow' if key in ('oni','ghost') else 'arcane')
    def form(key,name,code,steps,**opts):
        mask=key+'_mask'
        s.add(name,code,steps,formStatus=sid(mask),requires=opts.pop('requires',has(mask,'self')),**opts)
    for name,key,scale,accuracy,dash in [('豪鬼猛击','oni_slam','1.1+.1*Q',.75,False),('豪鬼冲锋','oni_charge','.5+.1*Q',1.2,True)]:
        form('oni',name,key,([move(6)] if dash else [])+[hit(scale,accuracy=accuracy,useWeaponType=True),save('body',push(1.5))],slot='weapon',cells=4 if dash else 2,template='DashStrike' if dash else 'MeleeSlash')
    state('oni_possession','豪鬼缠身',dict(STR='1+strength',AGI='1+.5*strength',WIL='-1-strength',INT='-1-strength'),triggers=[trigger('on:roundEnd',[op('consumeStatus',target='self',statusId=sid('oni_possession'),amount=2)])],duration=None,boundStatus=sid('oni_mask'))
    form('oni','豪鬼缠身','oni_possession',[permanent('oni_possession')],side='self')
    form('oni','豪鬼终结','oni_finisher',[hit('1.5+.1*Q',accuracy=.5,critBonus=.05,useWeaponType=True),remove('oni_mask')],slot='weapon')
    form('fox','灵狐步伐','fox_step',[dict(move(9),blockBonus=expr('SL*(1+.5*Q)'))],side='ground',cells=6,aimedMove=True,template='DashStrike')
    state('fox_feint','狡黠虚招',group(DODGE,'-4*strength'),negative=True)
    form('fox','狡黠虚招','fox_feint',[save('mental',apply('marked',1,3,'target'),apply('fox_feint','SL*(1+.5*Q)',1,'target'))])
    form('fox','狐之灵道','fox_path',[zone('fox_path',turns='3+2*Q',attributes=dict(BLOCK_BYPASS='.1+.01*strength'))],side='ground',kind='magic',template='GroundZoneDecal')
    form('fox','狐之啮咬','fox_bite',[hit(1,'cold','magic',base='(6+2*Q)*SL'),apply('marked',1),save('body',apply('root',1,1,'target'))],kind='magic',element='cold')
    form('ghost','幽灵之触','ghost_touch',[hit(.75,'shadow','magic',useWeaponType=True),save('magic',op('loseResource',resource='mp',amount='(4+2*Q)*SL',target='target'),gain('mp','(4+2*Q)*SL'))],slot='weapon',kind='magic',element='shadow')
    form('ghost','化形为虚','incorporeal_escape',[op('adjustIncoming',amount='-incomingDamage'),conditional(gain('hp','2*SL'),'SL>=20 and .5*self.mp>4*SL'),op('loseResource',target='self',resource='mp',amount='.5*self.mp'),remove('ghost_mask')],side='self',requires=has('ghost_mask','self')+' and self.mp>2',rule=reaction(s,'incorporeal_escape','pre:damage',INCOMING+' and isAttack','self'))
    form('ghost','幽灵之视','ghost_sight',[conditional(save('magic',op('removeStatus',target='target',tag='concealment'),apply('marked',1,3,'target')),"hasFlag(target,'hidden')")],area=True,tags_=['reveal'],kind='magic',rangeBonus='3*Q')
    form('stellar','星空碎片','star_shard',[hit(1,'arcane','magic',base='(10+2*Q)*SL')],kind='magic')
    form('stellar','晨星挥击','morningstar_swing',[hit(.8,useWeaponType=True),hit(.3,'arcane','magic',followHit=True),conditional(save('magic',apply('marked',1,3,'target')),'SL>=20')],slot='weapon',segments=2)
    form('stellar','星空护盾','star_shield',ward('star_shield','4*SL','3+2*Q','self'),side='self',kind='magic')
    form('stellar','闪烁传送术','blink_step',[selfbuff('blink_step','1+.05*SL+Q',3)],side='self',kind='magic')
    for name,key in [('刀类行家','saber_expert'),('剑术行家','sword_expert'),('轻甲行家','light_armor_expert')]:inherit(s,name,'v04.blademaster.'+key)
    dodge_expert(s,'近战闪避行家','melee')

def assassin(s):
    obs=val('observe'); designated="ownsStatus(target,self,'"+sid('assassination_target')+"')"
    hidden=has('assassin_stealth','self'); assigned=has('contract_open','self')
    state('assassination_target','刺杀指名',flags=['noCleanse'],exclusiveSource=True,perSource=True)
    state('contract_open','刺杀指名已指定',flags=['noCleanse'])
    s.add('敌对观察','observe_enemy',[apply('observe',f'3+.1*SL+2*Q+(2 if {has("observe")} else 0)')])
    s.add('刺杀指名','designate',[apply('marked',1),apply('assassination_target',1,'3+2*Q'),selfbuff('contract_open',1,'3+2*Q')],requires=obs+' >= 5',rule=rank_stats(MAX_HP='SL'))
    st=state('assassin_stealth','刺客潜匿',flags=['hidden'],blockedStat='REVEALED',triggers=[
        trigger('post:skill',[remove('assassin_stealth')],SOURCE+" and not hasTag(skill,'stealth_safe')"),
        trigger('post:damage',[remove('assassin_stealth')],SELF+' and ctx.final>0'),
        trigger('pre:damage',[op('ctx.set',key='rawDamage',value='ctx.rawDamage*(1+.015*strength)')],SOURCE+" and hasTag(skill,'assassination')")])
    st['tags']=['concealment','break_on_move']
    safe=['stealth_safe']
    s.add('刺客潜匿','assassin_stealth',[selfbuff('assassin_stealth')],side='self',tags_=safe,element='shadow')
    s.add('潜匿观察','hidden_observation',[apply('marked',1),apply('observe','1+.1*SL+Q')],requires=hidden,tags_=safe,cells=8)
    state('assassin_preparation','刺杀准备',triggers=[trigger('pre:damage',[op('ctx.set',key='rawDamage',value='ctx.rawDamage+2*strength')],SOURCE+' and '+designated)])
    s.add('刺杀准备','prepare',[selfbuff('assassin_preparation','SL*(1+.2*Q)',3)],side='self',requires=assigned,tags_=safe)
    for k,title,el in [('venom','中毒','blunt'),('laceration','溃烂流血','slash')]:
        state(k,title,negative=True,triggers=[trigger('on:roundStart',[dict(dmg('strength',el,'self'),unmitigated=True)])])
    for name,code,effect in [('淬毒武器','venom_weapon',apply('venom','strength',3,'target')),('溃烂武器','festering_weapon',apply('laceration','strength',3,'target')),
        ('致命武器','deadly_weapon',dmg('lastDamage*(.05+.001*strength)','pierce')),('暗夜武器','night_weapon',dmg('4*strength','shadow'))]:
        state(code,name,triggers=[trigger('post:attack',[save('magic' if code=='night_weapon' else 'body',effect,who='target')],SOURCE+' and ctx.hit>0 and self.factionId!=target.factionId')])
        s.add(name,code,[selfbuff(code,'SL*(1+.2*Q)','1+2*Q')],side='self',requires=assigned,tags_=safe)
    s.add('潜匿步伐','hidden_step',[dict(move('6+3*Q'),limitFrontAt=20)],side='ground',requires=hidden,cells=6,tags_=safe,template='DashStrike',aimedMove=True)
    for name,key,scale,bonus in [('骤然刺杀','sudden_kill',1.5,.2),('夺命刺杀','lethal_kill',1.2,0),('舍身刺杀','sacrificial_kill',1.5,.25),('手枪狙杀','pistol_execution',1.25,.15)]:
        gun=key=='pistol_execution';lethal=key=='lethal_kill'
        h=hit(f'({scale}+({bonus} if {has("marked")} else 0))*(1+.01*Q*{obs})','pierce','ranged' if gun else 'melee',1.1 if gun else 1.25,useWeaponType=True)
        if lethal:h.update(critScale=expr(f'.1+(.1 if {has("marked")} else 0)'),critMultiplierAdd=expr('.25+.5*SL'))
        steps=[invoke('weapon','pistol' if gun else None),h,conditional(remove('observe','target'),'SL>=20'),dict(remove('marked','target'),independent=True),remove('assassin_stealth'),selfbuff('marked',1,3)]
        s.add(name,key,steps,requires=(hidden+' and ' if key=='sudden_kill' else '')+designated,kind='ranged' if gun else 'melee',cells=8 if gun else 2,
              tags_=['assassination'],template='ProjectileBeamSky' if gun else 'MeleeSlash',**(dict(hpCostFraction=.25,mpCostFraction=.25) if key=='sacrificial_kill' else {}))
    inherit(s,'瞄准','v04.marksman.aim')
    s.add('刺杀者之诅咒','killers_curse',[save('magic',op('statusEdit',target='target',tag='debuff',extend=2,otherwise=[op('randomBranch',target='target',branches=[dict(weight=1,steps=[apply(k,'SL',3,'target')]) for k in ('venom','laceration')])])),conditional(apply('marked',1),'SL>=20')],kind='magic',element='shadow')
    s.add('反应后撤','reactive_retreat',[op('evadeReach',distance='3+3*Q')],side='self',template='DashStrike',rule=reaction(s,'reactive_retreat','pre:attack',INCOMING,'self'))
    s.add('血腥突刺','bloody_lunge',[move(9),hit(.8,useWeaponType=True),save('body',apply('bleed',f'SL if {has("marked")} else .5*SL',3,'target')),remove('marked','target')],slot='weapon',cells=6,rangeBonus='3*Q',template='DashStrike',segments=2)
    s.add('反应撕扯','reactive_rend',[save('body',change('bleed','(.5+.25*Q)*SL','target'))],rule=reaction(s,'reactive_rend','post:applyStatus',f"ctx.statusId=='{sid('bleed')}' and self.id!=ctx.sourceId and target.factionId!=self.factionId"))
    s.add('抓住机会','seize_opening',[hit(.6,useWeaponType=True)],slot='weapon',rangeBonus='3*Q',rule=reaction(s,'seize_opening','post:attack',"ctx.hit>0 and self.id!=source.id and source.factionId==self.factionId and target.factionId!=self.factionId and hasTag(skill,'melee')"))
    state('last_smile','临终微笑',flags=['noHealing','noCleanse'],duration=None)
    s.add('临终微笑','last_smile',[hit(1.2,useWeaponType=True),permanent('last_smile',1)],slot='weapon',rangeBonus='3*Q',rule=reaction(s,'last_smile','pre:lethal',INCOMING,'source'))
    for name,key in [('匕首行家','dagger_expert'),('轻甲行家','light_armor_expert'),('剑术行家','sword_expert')]:inherit(s,name,'v04.blademaster.'+key)
    dodge_expert(s,'近战闪避行家','melee')
    s.add('手枪行家','pistol_expert',rule=dict(equipmentTag='pistol',stats=stats(**group('RANGED_ACCURACY RANGED_EVADE PIERCE_DAMAGE','SL')),levels=[dict(tag='ranged_attack',add=expr('.05*SL*Q'))]))

def spellknight(s):
    charge='spell_charge';v=val(charge,'self');amount='1+Q'
    state(charge,'魔剑蓄能',group('MELEE_ACCURACY MAGIC_ACCURACY','2*strength'),blockedStat='CHARGE_IMMUNITY')
    def stack(n,initial=None):
        return op('chargeStatus',target='self',statusId=sid(charge),amount=n,strength=initial or n,duration=3,extend=1)
    s.add('魔剑蓄能',charge,[stack(amount)],side='self',rule=rank_stats(MAX_MP='2*SL'),element='arcane')
    for name,key,base,inc,maximum,reach in [('魔剑怒斩','arcane_cleave',1.2,.1,2,0),('魔剑横扫','arcane_sweep',.75,.05,1.2,3),('魔剑投枪','arcane_javelin',.8,.1,1.5,6)]:
        magic=key=='arcane_javelin'
        s.add(name,key,[hit(f'min({maximum},{base}+{inc}*{v})','arcane','magic' if magic else 'melee','1+.2*Q' if not reach else 1),remove(charge)],slot='weapon',kind='magic' if magic else 'melee',element='arcane',rangeBonus=f'{reach}*Q' if reach else 0,area=key=='arcane_sweep')
    st=state('spell_guard','魔剑护身',group(phys+' ARCANE_DEFENSE SAVE_MAGIC SAVE_BODY','2*strength'),
        triggers=[trigger('post:damage',[op('chargeFromDamage',target='self',statusId=sid(charge),meterStatus=sid('spell_guard'),amount='ctx.final',threshold=expr('max(1,.1*self.maxMp)'))],SELF+" and ctx.damageType=='arcane'")])
    st['values']['meter']=dict(initial=0)
    s.add('魔剑护身','spell_guard',[selfbuff('spell_guard')],side='self',element='arcane')
    state('charge_immunity','蓄能封止',dict(CHARGE_IMMUNITY=1),flags=['noCleanse'],duration=None)
    s.add('魔剑解放','spell_release',[hit(f'1.5+.05*max(0,{v}-5)','arcane'),save('magic',dmg(f'(6+max(0,{v}-5))*SL','arcane'),push(1.5)),remove(charge),permanent('charge_immunity',1)],requires=v+' >= 5',slot='weapon',area=True,capBonus='2*Q',element='arcane')
    s.add('魔能抵挡','mana_parry',[op('adjustIncoming',amount='-(4+2*Q)*SL'),conditional(stack(1),"incomingType=='arcane'")],side='self',kind='magic',element='arcane',extraMp=expr('2*SL*Q'),rule=reaction(s,'mana_parry','pre:damage',INCOMING+' and isAttack','self'))
    state('burst_deadline','魔能爆发时限',triggers=[trigger('on:roundEnd',[remove(charge),permanent('charge_immunity',1),remove('burst_deadline')])])
    s.add('魔能爆发','mana_burst',[stack('4+Q','5+Q'),selfbuff('burst_deadline',1,1)],side='self',rule=rank_stats(MAX_MP='SL'),element='arcane')
    s.add('魔能闪烁','blink_strike',[op('teleport'),hit(.75,useWeaponType=True),conditional(stack(1),'lastCritical')],slot='weapon',rangeBonus='3*Q',template='DashStrike',element='arcane')
    for name,key in [('重甲行家','heavy_armor_expert'),('剑术行家','sword_expert'),('重型近战行家','heavy_weapon_expert'),('骑士武艺训练','knight_training'),('决斗指定','designate_duel'),('决斗突袭','duel_charge'),('决斗打击','duel_strike'),('决斗反击','duel_counter'),('决斗者姿态','duelist_stance'),('防御者姿态','defender_stance'),('骑士风范','knightly_bearing')]:
        inherit(s,name,'v04.guardian.'+key)
    s.add('星空护盾','star_shield',ward('star_shield','4*SL','3+2*Q'),side='ally',kind='magic',element='arcane')
    s.add('星辉飞弹','star_missiles',[hit(1,'arcane','magic',base='3*SL',autoHit=True)],slot='focus',kind='magic',capBonus='2*Q',element='arcane',segments=3)
