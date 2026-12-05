from compile_v04_m3 import DODGE, SAVES, hit
from v04_m3_casters import reaction
from v04_dsl import (R,tags,expr,op,stats,group,phys,acc,ele,sid,has,val,trigger,status,
    apply,remove,change,dmg,push,move,gain,save,conditional,invoke,rank_stats)

FLOW=val('martial_flow','self')
RAGE=has('rage','self')
GUARD=has('guarding','self')
MARK=has('marked')
SOURCE='self.id == ctx.sourceId'
INCOMING='self.id == target.id and self.factionId != source.factionId'
FIVE=FLOW+' >= 5'
TEN=FLOW+' >= 10'
def strength(factor):return f'SL*(1+{factor}*Q)'
def martial_statuses():
    tags.update(('side_weapon','sword','saber','dagger','two_handed','rage','rage_bonus','stance','martial_mastery','movement','divine'))
    status('knight_ward','骑士守护',triggers=[trigger('pre:damage',[dict(op='shareDamage',range=expr('(6+.05*SL)*1.5'),fraction=expr(1))])])
    R['statuses'][sid('knight_ward')].update(exclusiveSource=True,pairedStatus=sid('guarding'))
    status('guarding','守护者')
    status('guardian_oath','守护誓言',dict(OUTGOING_DAMAGE_PCT='-.5*strength',DAMAGE_REDUCTION='.0025*strength'))
    status('steadfast','坚定不移',{**group('SLASH_RESIST_FLAT PIERCE_RESIST_FLAT BLUNT_RESIST_FLAT','strength'),
        **group('FIRE_RESIST_FLAT LIGHTNING_RESIST_FLAT ICE_RESIST_FLAT HOLY_RESIST_FLAT SHADOW_RESIST_FLAT','.5*strength')})
    R['statuses'][sid('steadfast')].update(pairedStatus=sid('knight_ward'),wardDistance=3)
    status('guard_weaken','守护者弱化',triggers=[trigger('pre:damage',[op('ctx.set',key='rawDamage',value='max(0,ctx.rawDamage*(1-.05*Q)-2*strength)')],SOURCE+' and '+has('knight_ward'))],negative=True)
    status('cover_action','掩护行动',group(DODGE+' '+SAVES,'strength'))
    status('rally_cry','振奋呐喊',group('MELEE_ACCURACY MELEE_EVADE RANGED_EVADE SAVE_MENTAL','strength'))
    status('hold_ground','坚守阵地',group(phys,'strength'))
    status('duelist_stance','决斗者姿态',{**group('MELEE_ACCURACY MELEE_EVADE','2*strength'),**group(phys,'strength')})
    status('defender_stance','防御者姿态',dict(ATTACK_DAMAGE='-2*strength',**group('SLASH_RESIST_FLAT PIERCE_RESIST_FLAT BLUNT_RESIST_FLAT FIRE_RESIST_FLAT ICE_RESIST_FLAT LIGHTNING_RESIST_FLAT ARCANE_RESIST_FLAT SHADOW_RESIST_FLAT HOLY_RESIST_FLAT','strength')))
    R['statuses'][sid('duelist_stance')]['statRequiresStatus']=sid('marked')
    R['statuses'][sid('defender_stance')].update(conditionalStatus=sid('marked'))
    R['statuses'][sid('defender_stance')]['stats']['DAMAGE_REDUCTION']=expr('conditionActive*(.05+.05*Q)')
    status('martial_flow','武道心流',dict(MAX_MP_PCT='strength',MELEE_ACCURACY='2*strength',MELEE_EVADE='2*strength'),[
        trigger('on:roundStart',[change('martial_flow',-1)]),
        trigger('post:damage',[change('martial_flow',2)],SOURCE+' and focusedAttack and ctx.final >= 5*actorLevel'),
        trigger('post:attack',[change('martial_flow',-1)],'self.id == target.id and ctx.hit > 0'),
        trigger('post:defeat',[change('martial_flow',2)],SOURCE+' and focusedAttack and target.factionId != self.factionId and target.LEVEL >= actorLevel-5'),
        trigger('post:attack',[change('martial_flow',2)],SOURCE+" and focusedAttack and hasTag(skill,'melee') and ctx.critical > 0"),
        trigger('post:defeat',[change('martial_flow',-10)])],flags=['noCleanse'])
    R['statuses'][sid('martial_flow')].update(requireFocus=True,retainInDungeon=True)
    R['statuses'][sid('martial_flow')]['values']['strength']['min']=0
    for k,n,at,point,cond in [('aggressive_stance','激进姿态',dict(MELEE_ACCURACY='strength*(1+Q)',ATTACK_DAMAGE='.5*strength'),'post:damage',SOURCE+' and focusedAttack and ctx.final > 0'),
        ('evasive_stance','闪躲姿态',{**group(DODGE,'strength'),'MELEE_EVADE':'strength*(1+Q)'},'post:attack','target.id == self.id and ctx.hit == 0')]:
        status(k,n,at,[trigger(point,[change('martial_flow',1),change(k,1,name='uses')],cond+f" and statusValue(self,'{sid(k)}','uses') < 5"),
            trigger('on:roundStart',[change(k,-5,name='uses')])])
        R['statuses'][sid(k)]['values']['uses']=dict(initial=0,min=0,max=5)
    status('rage','狂暴',{**group(DODGE,'-strength'),**group('SAVE_BODY SAVE_MENTAL ATTACK_DAMAGE','strength'),
        'MAX_HP':'2*strength','HP_REGEN':'.5*strength'},[
        trigger('post:attack',[change('rage',1,name='attacked')],SOURCE),
        trigger('on:roundEnd',[conditional(remove('rage'),f"statusValue(self,'{sid('rage')}','attacked') == 0"),change('rage',-1,name='attacked')]),
        trigger('post:defeat',[op('statusEdit',target='self',statusId=sid('rage'),extend=1)],SOURCE+' and self.factionId != target.factionId')])
    rage=R['statuses'][sid('rage')];rage['requiredTags']=['attack','movement','rage'];rage['forbiddenTags']=['magic','divine'];rage['values']['attacked']=dict(initial=0,min=0,max=1)
    for k,n,at in [('superstitious','迷信狂暴',dict(SAVE_MAGIC='2*strength',HOLY_DEFENSE='strength',SHADOW_DEFENSE='strength',HEAL_RECEIVED_PCT='10*Q')),
        ('profane','亵渎狂暴',dict(SAVE_MENTAL='-2*strength',HEAL_RECEIVED_PCT=-50,ARCANE_DEFENSE='2*strength*Q')),
        ('assault','强袭狂暴',dict(SAVE_ENVIRONMENT='2*strength',DEBUFF_BODY_ACCURACY='2*strength',MELEE_EVADE='strength',BLOCK_ADVANTAGE='Q')),
        ('hulking','豪躯狂暴',dict(SAVE_BODY='2*strength',MAX_HP='2*strength',HP_REGEN='.5*strength',PUSH_ADVANTAGE='Q')),
        ('shadow','暗影狂暴',dict(SHADOW_DEFENSE='2*strength',SHADOW_DAMAGE='strength',SEE_HIDDEN='Q')),
        ('bloody','浴血狂暴',{}),('adrenaline','肾上腺素激增',dict(INITIATIVE='strength',MAIN_ACTION_COUNT='Q',SUB_ACTION_COUNT='1-Q'))]:
        tr=[]
        if k=='bloody':tr=[trigger('post:damage',[gain('hp','.5*strength')],SOURCE+' and '+has('bleed')),trigger('pre:attack',[op('ctx.set',key='critChance',value='ctx.critChance+.05*Q')],SOURCE+' and '+has('bleed'))]
        if k=='profane':tr=[trigger('pre:damage',[op('ctx.set',key='rawDamage',value='ctx.rawDamage*(1+.005*strength)')],SOURCE+" and (hasTag(target,'magic') or hasTag(target,'divine'))")]
        status('rage_'+k,n,at,tr);R['statuses'][sid('rage_'+k)]['boundStatus']=sid('rage')
    status('rage_training','狂怒战吼');R['statuses'][sid('rage_training')]['levels']=[dict(tag='rage_entry',add=expr('strength'))];R['statuses'][sid('rage_training')]['duration']=None
    status('spellbreak','断法',dict(MAGIC_ACCURACY='-2*strength',MP_SURCHARGE='strength'),negative=True)
    status('profane_wound','回复削弱',dict(HEAL_RECEIVED_PCT='-1-.5*strength',HEAL_GIVEN_PCT='-1-.5*strength'),negative=True)
    status('seismic_charge','撼地蓄能');R['statuses'][sid('seismic_charge')]['pushBonus']=expr('1.5*(1+.05*strength)')
    for k,n,st in [('rending_charge','撕裂蓄能','bleed'),('spellbreak_charge','断法蓄能','spellbreak'),('profane_charge','亵渎蓄能','profane_wound'),('hamstring_charge','斩足蓄能','root')]:
        condition=SOURCE+" and hasTag(skill,'melee') and ctx.hit > 0"
        if st in ('spellbreak','profane_wound'):condition+=" and (hasTag(target,'magic') or hasTag(target,'divine'))"
        status(k,n,triggers=[trigger('post:attack',[save('body',apply(st,'strength','1+.05*strength' if st=='root' else 3,'target'),who='target'),remove(k)],condition)])

def expert(s,n,key,tag,attributes,filtertag=None,factor=.05):
    tags.update((tag,filtertag or 'melee_attack'))
    s.add(n,key,element='pierce' if tag in ('dagger','polearm') else 'blunt' if tag in ('hammer','shield','heavy_shield') else 'slash',rule=dict(equipmentTag=tag,stats=stats(**attributes),levels=[dict(tag=filtertag or 'melee_attack',add=expr(f'{factor}*SL*Q'))]),tags_=['martial_mastery'])

def weapon_expert(s,n,key,tag,damage):
    expert(s,n,key,tag,group('MELEE_ACCURACY MELEE_EVADE '+damage,'SL'))
    R['skills'][s.skills[-1]]['passiveRule']['focusExpert']=True

def guardian(s):
    def add(name,key,steps=(),**kw):
        shield=key.startswith('shield_')
        support=not any(step.get('op')=='attack' for step in steps)
        s.add(name,key,steps,element='blunt' if shield else 'holy' if support else 'slash',**kw)
    add('骑士守护','knight_guard',[apply('knight_ward'),apply('guarding','SL',3,'self'),conditional(apply('guardian_oath','.5*SL',3,'self'),'SL >= 20')],requires='target.id != self.id',side='ally')
    add('守护者坚韧','guardian_resolve',rule=rank_stats(MAX_HP='2*SL',**group(SAVES,'SL')))
    def extend(who,st):return op('statusEdit',target=who,statusId=sid(st),extend='(1+Q) if hitTarget else Q',independent=True)
    add('守护者冲锋','guardian_charge',[move(6),hit(.5),extend('self','guarding')],requires=GUARD,template='DashStrike')
    add('防御反击','defensive_riposte',[conditional(move('3+3*Q'),'initialDistance > 1.5'),hit('.5 if initialDistance > 1.5 else .75',requireReach=True)],rule=reaction('v04.guardian.defensive_riposte','post:damage',INCOMING+' and '+GUARD,'source'))
    add('坚定不移','steadfast',[apply('steadfast',strength('.2'))],requires=GUARD)
    add('守护者打击','guardian_strike',[hit(.5),save('body',apply('guard_weaken','SL',3,'target'))],requires=GUARD)
    add('守护誓言','guardian_oath',[apply('guardian_oath','SL','3+2*Q')])
    expert(s,'盾牌行家','shield_expert','shield',group(DODGE,'SL'),'shield',.1)
    expert(s,'重型盾牌行家','heavy_shield_expert','heavy_shield',group(phys+' '+ele+' ARCANE_DEFENSE HOLY_DEFENSE SHADOW_DEFENSE','SL'),'shield',.1)
    add('掩护行动','cover_action',[apply('cover_action','SL*(1+Q)'),apply('marked',1,3,'self')])
    add('盾牌突击','shield_charge',[move(3),hit('1.1+.1*Q','blunt'),save('body',push(1.5))],tags_=['shield'],template='DashStrike')
    add('盾牌撼地','shield_quake',[hit(.75,'blunt'),save('body',push('1.5*(1+Q)'))],area=True,tags_=['shield'])
    add('骑士武艺训练','knight_training',rule=dict(stats=stats(MELEE_ACCURACY='SL'),levels=[dict(tag='martial_mastery',add=expr('.05*SL'))]))
    add('决斗指定','designate_duel',[apply('marked',1),apply('marked',1,3,'self')])
    for n,k,f in [('决斗突袭','duel_charge',1.1),('决斗打击','duel_strike',1.2),('决斗反击','duel_counter',.75)]:
        steps=([move(6)] if k=='duel_charge' else [])+[hit(f'{f}+.05*Q'),op('consumeStatus',target='target',statusId=sid('marked'),amount=1),apply('marked',1,3,'self')]
        if k=='duel_counter':steps.append(apply('marked',1))
        add(n,k,steps,requires=MARK,template='DashStrike' if k=='duel_charge' else 'MeleeSlash',rule=reaction('v04.guardian.'+k,'post:attack',INCOMING+" and ctx.hit > 0 and hasTag(skill,'melee') and "+has('marked','source'),'source') if k=='duel_counter' else None)
    add('决斗者姿态','duelist_stance',[remove('defender_stance'),apply('duelist_stance',strength('.5'),'3','self')],side='self',tags_=['stance'])
    add('防御者姿态','defender_stance',[remove('duelist_stance'),apply('defender_stance','SL',3,'self')],side='self',tags_=['stance'])
    add('骑士风范','knightly_bearing',rule=dict(readStat='CHA',stats=stats(CHA='1+.05*SL',**group('SAVE_MAGIC SAVE_MENTAL','2*max(0,linkedStat-5)'),**group('SAVE_BODY SAVE_ENVIRONMENT','2*max(0,linkedStat-5)*Q'))))
    for n,k in [('振奋呐喊','rally_cry'),('坚守阵地','hold_ground')]:add(n,k,[apply(k,strength('.5'))],side='ally',area=True)
    expert(s,'重甲行家','heavy_armor_expert','heavy_armor',group('MAX_HP SLASH_RESIST_FLAT PIERCE_RESIST_FLAT BLUNT_RESIST_FLAT','SL'),'heavy_armor',.1)
    weapon_expert(s,'剑术行家','sword_expert','sword','SLASH_DAMAGE PIERCE_DAMAGE')
    weapon_expert(s,'重型近战行家','heavy_weapon_expert','heavy_melee','SLASH_DAMAGE PIERCE_DAMAGE')

def blademaster(s):
    add=s.add
    add('专一擅长','weapon_focus',rule=dict(focusTypes='sword saber axe hammer dagger polearm heavy_melee'.split(),focusBonus=expr('.1*SL+5*Q'),focusHands=1,stats=stats(MELEE_ACCURACY='4*SL',MELEE_EVADE='4*SL',ATTACK_DAMAGE='2*SL')))
    add('武道心流','martial_flow',rule=dict(fixedLevel=True,initialStatus=sid('martial_flow')))
    add('双持训习','dual_discipline',rule=dict(equipmentTag='side_weapon',focusHands=2,stats=stats(MELEE_EVADE='2*SL',INITIATIVE='2*SL',DUAL_DAMAGE='SL',SUB_ACTION_COUNT='Q')))
    add('单持专注','single_focus',rule=dict(focusHands=1,emptySlot='offhand',absentTag='two_handed',stats=stats(MELEE_ACCURACY='4*SL',MELEE_EVADE='SL',ATTACK_DAMAGE='2*SL',**group(phys,'2*SL*Q'))))
    main=invoke('weapon');off=invoke('offhand','side_weapon')
    add('副手强袭','offhand_assault',[off,hit(f'.9 if {FIVE} else .8')],rangeBonus='1.5*Q')
    add('双武器乱舞','dual_flurry',[main,hit(f'1.05 if {FIVE} else 1'),off,hit(f'.75+.15*T+(.05 if {FIVE} else 0)')],segments=2)
    sequence=[]
    for i,factor in enumerate([1,.8,.6,.4]):
        sequence.extend([off if i%2 else main,conditional(hit(str(factor)+('+.05*Q' if i else '')),f'targetIndex == {i}')])
    add('高等剑刃风暴','blade_tempest',sequence,area=True,segments=4,rangeStatus=dict(statusId=sid('martial_flow'),threshold=5,bonus=1.5))
    add('双武器撕裂','twin_rend',[main,hit('.75+.05*Q'),off,hit('.5+.05*Q'),conditional(apply('bleed',f'1.5*SL if {FIVE} else SL'), 'hitCount >= 2')],segments=2)
    add('专注一击','focused_strike',[main,hit(f'1.2 if {TEN} and SL >= 20 else 1.1 if {FIVE} else 1',accuracy=f'1.75 if SL >= 20 and {TEN} else 1.5')])
    add('剑圣格挡','blade_parry',[main,op('adjustIncoming',amount=f'-weaponDamage-(10 if {FIVE} else 0)-(10*Q if {TEN} else 0)')],side='self',requires='mainHandFocused',rule=reaction('v04.blademaster.blade_parry','pre:damage',INCOMING,'self'))
    add('抓住破绽','seize_opening',[main,hit(.75,accuracy=f'1.2 if {FIVE} else 1')],requires='mainHandFocused',rangeBonus='3*Q',rule=reaction('v04.blademaster.seize_opening','post:attack',"self.id != source.id and self.factionId == source.factionId and self.factionId != target.factionId and ctx.hit > 0 and hasTag(skill,'melee')",'target'))
    add('流水步法','flow_step',[op('move',target='self',direction='forward',distance=6,avoidBelowLevel=expr('actorLevel'),avoidAdvantage=expr('SL >= 20'))],aimedMove=True,requires=FIVE,side='ground',cells=4,template='DashStrike',tags_=['movement'])
    add('心流猛击','flow_strike',[main,hit('1.2+.05*Q'),conditional(change('martial_flow',2),'hitTarget')],requires=FIVE)
    add('流光突袭','flow_rush',[main,move(6),hit('.75 if targetIndex == 0 else .5 if targetIndex == 1 else .25'),change('martial_flow',f'5-({FLOW})')],area=True,aimedMove=True,requires=TEN,template='DashStrike',targetCapacity=expr(f'3+floor(({FLOW}-10)/(2-Q))'),cells=4)
    rush=R['skills'][s.skills[-1]]
    rush.pop('radius');rush.update(shape='Capsule',width=1.5,length=6,maxTargets=expr(100))
    add('同态复仇','equal_revenge',[main,hit(1)],requires=TEN,rangeBonus='3*Q',rule=reaction('v04.blademaster.equal_revenge','post:attack',INCOMING+" and hasTag(skill,'melee') and "+TEN,'source'))
    R['skills'][s.skills[-1]]['passiveRule']['triggers'][0]['effects'][0]['mirrorRoll']=True
    add('最终处决','execution',[main,hit(1,accuracy=2,critBonus=1,critFactor=expr('1+.25*Q')),change('martial_flow','-'+FLOW)],requires=FLOW+' >= 20')
    for n,k,other in [('激进姿态','aggressive_stance','evasive_stance'),('闪躲姿态','evasive_stance','aggressive_stance')]:
        add(n,k,[remove(other),apply(k,'SL',5,'self')],side='self',tags_=['stance'])
    add('沉心静气','center_mind',[change('martial_flow',2)],side='self')
    for n,key,tag,damage in [('剑术行家','sword','sword','SLASH_DAMAGE PIERCE_DAMAGE'),('重型近战行家','heavy_weapon','heavy_melee','SLASH_DAMAGE PIERCE_DAMAGE'),
            ('刀类行家','saber','saber','SLASH_DAMAGE PIERCE_DAMAGE'),('斧类行家','axe','axe','SLASH_DAMAGE BLUNT_DAMAGE'),('锤类行家','hammer','hammer','BLUNT_DAMAGE'),('匕首行家','dagger','dagger','PIERCE_DAMAGE'),('长武器行家','polearm','polearm','PIERCE_DAMAGE')]:
        weapon_expert(s,n,key+'_expert',tag,damage)
    expert(s,'轻甲行家','light_armor_expert','light_armor',group(DODGE,'SL'),'light_armor',.1)

def berserker(s):
    add=s.add
    add('狂暴','rage',[apply('rage','SL',3,'self'),op('chooseBonuses',group='rage',count='1+Q',duration=3)],side='self',requires='not '+RAGE,tags_=['rage','rage_entry'])
    def attack(n,k,steps,**kw):add(n,k,steps,requires=RAGE,tags_=['rage','attack'],**kw)
    attack('暴怒连击','raging_flurry',[invoke('weapon'),hit(.75),hit(.75),conditional(hit(.5),'SL >= 20')],segments=3)
    attack('野性冲撞','wild_charge',[move(6),save('body',dmg('2*SL','blunt'),push(3))],area=True,cells=4,capBonus='2*Q',template='DashStrike')
    attack('鲁莽打击','reckless_blow',[invoke('weapon'),hit('1.25+.1*Q',accuracy=.5,critBonus=.05)])
    attack('横扫千军','sweep',[invoke('weapon'),hit('.5+.1*Q'),save('body',push(1.5))],area=True)
    attack('野兽猛踢','beast_kick',[save('body',dmg('4*SL','blunt'),dict(push(6),distanceMax=expr('9+3*Q')))])
    attack('蛮力抓取','brute_grasp',[invoke('weapon'),save('body',dmg('2*SL','blunt'),dict(push(6),direction='toward'),conditional(dict(hit(.5),target='target'),'SL >= 20 and distance(self,target) < 1'))])
    for n,k in [('迷信狂暴','superstitious'),('亵渎狂暴','profane'),('强袭狂暴','assault'),('豪躯狂暴','hulking'),('暗影狂暴','shadow'),('浴血狂暴','bloody'),('肾上腺素激增','adrenaline')]:
        add(n,'rage_'+k,rule=dict(bonusGroup='rage',linkedStatus=sid('rage_'+k)),tags_=['rage_bonus'])
    add('复仇还击','vengeful_riposte',[op('adjustIncoming',amount='incomingDamage*.2'),invoke('weapon'),conditional(move(3),'initialDistance > 1.5'),hit('1 if initialDistance > 1.5 else 1.2',requireReach=True),conditional(apply('marked',1),'SL >= 20')],rule=reaction('v04.berserker.vengeful_riposte','pre:damage',INCOMING,'source'),cells=4)
    add('粗粝表皮','rough_hide',rule=dict(absentTag='heavy_armor',excludeBonusTag='shield',stats=stats(**group(phys,'SL*(1+Q*equippedBonus)'))))
    add('狂怒战吼','fury_cry',[dict(op='applyStatus',target='self',statusId=sid('rage_training'),
        strength=expr('1+.1*SL+(5 if self.hp < .75*self.maxHp else 0)+(10*Q if self.hp < .5*self.maxHp else 0)')),op('trainBonuses',statusId=sid('rage_training'),group='rage',count=2)],side='self',requires='self.hp < .9*self.maxHp',tags_=['rage'])
    for n,k in [('撼地蓄能','seismic_charge'),('撕裂蓄能','rending_charge'),('断法蓄能','spellbreak_charge'),('亵渎蓄能','profane_charge'),('斩足蓄能','hamstring_charge')]:
        add(n,k,[apply(k,strength('.5'),1,'self')],side='self',tags_=['rage'])
    weapon_expert(s,'重型近战行家','heavy_weapon_expert','heavy_melee','SLASH_DAMAGE PIERCE_DAMAGE')

