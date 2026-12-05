from compile_v04_m3 import ELEMENTS, DODGE, SAVES, hit, sacrifice, summon
from v04_dsl import (R, tags, expr, op, stats, group, phys, acc, sid, has, val, trigger,
                     status, apply, remove, change, dmg, push, gain, save, conditional, zone)

def spell(scale=1,element='arcane',**kw):
    return hit(scale,element,'magic',**kw)

def caster_statuses():
    tags.update(('star','radiant','totem','colossus','corpse','skeleton','construct','mechanical','elite_undead'))
    totems=[]
    for e in ELEMENTS:
        tag='element_'+e;tags.add(tag)
        totems.append(trigger('post:skill',[summon('totem_'+e,'strength')],f"self.id == ctx.sourceId and hasTag(skill,'{tag}')"))
        key='totem_ward_'+e
        status(key,'图腾之庇佑 · '+ELEMENTS[e],{('ICE' if e=='cold' else e.upper())+'_DEFENSE':'4*strength'})
    status('totem_call','元素图腾',triggers=totems)
    status('colossus_wrath','巨像之怒计数',flags=['noCleanse'],triggers=[
        trigger('post:attack',[change('colossus_wrath',1)],"source.ownerId == self.id and hasTag(source,'colossus')")])
    status('totem_curse','图腾之诅咒',group(acc+' '+DODGE,'-strength'),negative=True)
    status('death_lord','亡灵之主',flags=['noCleanse']);R['statuses'][sid('death_lord')]['capacityTag']='undead'
    status('slow','缓慢',dict(SUB_ACTION_COUNT='-strength',INITIATIVE='-strength',MOVE_METERS='-1.5*strength'),negative=True)
    status('greater_slow','高等缓慢',dict(MAIN_ACTION_COUNT='-strength',INITIATIVE='-strength',MOVE_METERS='-1.5*strength'),negative=True)
    status('stellar_haste','星空高等迅捷',dict(MAIN_ACTION_COUNT='strength',INITIATIVE='strength',MOVE_METERS='1.5*strength'))
    for key in ('stellar_haste','slow','greater_slow'):R['statuses'][sid(key)]['refreshTempo']=True
    status('star_shield','星空护盾',flags=['tempHp'])
    shield=R['statuses'][sid('star_shield')];shield['values']['hp']=dict(initial=0,min=0);shield['shieldEfficiency']=dict(arcane=2,magic=2)
    status('blink_step','闪烁传送',flags=['blinkMove'])
    status('mind_awake','心灵觉醒',group('INT CHA PER WIL','1+strength'))
    status('arcane_weapon','奥法武器',dict(MELEE_ACCURACY='strength',ARCANE_DAMAGE='2*strength'))
    status('arcane_armor','奥法护甲',{**group(phys,'-2*strength'),**group('FIRE_DEFENSE ICE_DEFENSE LIGHTNING_DEFENSE','strength'),'ARCANE_DEFENSE':'2*strength'})
    status('death_shroud','死气缠身',dict(HOLY_DEFENSE='2*strength',MAX_HP='4*strength',OUTGOING_DAMAGE_PCT=5))
    status('stunned','震慑',flags=['noActing'],negative=True);status('prone','倒地',flags=['noMoving'],negative=True)

def owned(tag,n=1): return f"ownedCount(self,'{tag}') >= {n}"
def reaction(skill,point,condition,recipient):
    if point in ('pre:damage','post:damage'):condition='isAttack and ('+condition+')'
    return dict(triggers=[trigger(point,[op('triggerSkill',skillId=skill,recipient=recipient)],condition)])

def shaman(s):
    add=s.add
    add('元素图腾','elemental_totem',[apply('totem_call','SL*(1+.2*Q)',10,'self')],side='self',
        rule=dict(initialStatus=sid('colossus_wrath')))
    take=sacrifice('totem')
    add('图腾之诅咒','totem_curse',[take,save('magic',apply('marked',1,3,'target'),apply('totem_curse','SL*(1+.5*Q)',3,'target'))],requires=owned('totem'))
    add('图腾之烈火','totem_flame',[take,spell(1.2,'fire',inheritElement=True)],slot='focus',element='fire',rangeBonus='6*Q',requires=owned('totem'))
    R['skills'][s.skills[-1]]['recipe']['inheritElement']=True
    wards=[conditional(apply('totem_ward_'+e,'SL','3+2*Q'),f"sacrificeElement == '{e}'") for e in ELEMENTS]
    add('图腾之庇佑','totem_ward',[take,*wards],side='ally',requires=owned('totem'))
    R['skills'][s.skills[-1]]['recipe']['inheritElement']=True
    condition="target.factionId == self.factionId and source.factionId != self.factionId and distance(self,target) <= 12 and "+owned('totem')
    for name,key,point,effects in [('图腾之替身','totem_substitute','pre:damage',[op('adjustIncoming',amount='-SL*(2+Q)')]),
          ('图腾之牺牲','totem_sacrifice','post:damage',[gain('hp','target.maxHp*.005*SL','target'),gain('mp','target.maxMp*.0025*SL*Q','target')])]:
        add(name,key,[take,*effects],side='ally',requires=owned('totem'),rule=reaction('v04.shaman.'+key,point,condition,'target'))
    initial="ownedCount(self,'totem')"
    add('图腾巨像','totem_colossus',[summon('colossus','SL',duration=1,actImmediately=True,
        bonuses=dict(MAIN_ACTION_COUNT=f'floor({initial}/4)',SUB_ACTION_COUNT='Q',ATTACK_DAMAGE='SL'))],side='self',template='SummonSpawn',requires=owned('totem',4))
    wrath=val('colossus_wrath','self')
    add('巨像之怒','colossus_wrath',[sacrifice('totem',order='all'),change('colossus_wrath','sacrificed'),
        summon('colossus','1.5*SL',duration='3+Q',actImmediately=True,clearOwnerStatus=sid('colossus_wrath'),
               bonuses=dict(MAIN_ACTION_COUNT=wrath,SUB_ACTION_COUNT=1,ATTACK_DAMAGE='1.5*SL'))],side='self',template='SummonSpawn',requires=wrath+' >= 4')
    for name,key in zip('寒冰箭 寒冰长枪 冰晶墙 冰晶护甲 冰晶剑 冻雨 暴风雪 火球术 爆发火焰 烈焰斗篷 火焰剑 地幔岩浆'.split(),
           'ice_arrow ice_lance ice_wall ice_armor ice_sword freezing_rain blizzard fireball flame_burst flame_cloak flame_sword mantle_magma'.split(),strict=True):
        s.copy(name,'v04.mage.'+key,'element_'+('cold' if key in 'ice_arrow ice_lance ice_wall ice_armor ice_sword freezing_rain blizzard'.split() else 'fire'))
    def cast(name,key,e,steps,**kw):add(name,key,steps,element=e,tags_=['element_'+e],slot='focus',**kw)
    cast('雷击术','lightning_strike','lightning',[spell(1.1,'lightning',base="weaponDamage+SL+typedDamage+(2*SL*T if hasTag(target,'construct') or hasTag(target,'mechanical') else 0)")])
    cast('闪电链','chain_lightning','lightning',[spell('.8 if targetIndex == 0 else .4 if targetIndex == 1 else .2','lightning')],segments=3)
    chain=R['skills'][s.skills[-1]];chain.update(shape='Chain',bounces=2,bounceRange=6,randomBounces=True,targetCapacity=expr('2+T'))
    cast('雷电束','lightning_beam','lightning',[spell('.75+.1*T','lightning'),save('body',apply('stunned',1,1,'target'))])
    cast('雷鸣震击','thunder_shock','lightning',[spell(.2,'lightning'),dict(save('body',apply('stunned',1,1,'target')),onPass=[push(1.5)])],area=True,capBonus='T')
    cast('风刃切割','wind_blades','slash',[spell(1,'slash')],area=True,capBonus='T')
    cast('狂风吹拂','gust','slash',[save('magic',push('1.5*(1+.1*SL)'))],area=True,rangeBonus='3*T')
    cast('扰乱之风','erratic_wind','slash',[save('magic',dict(push(1.5),direction='random',distanceMax=expr(4.5)))],area=True,capBonus='2*T')
    cast('大地震颤','earth_tremor','blunt',[save('magic',dmg('2*SL','blunt'),apply('prone',1,1,'target'))],area=True,rangeBonus='3*T')
    cast('陨石落','meteor','blunt',[spell('1+.1*T','blunt'),dict(save('body',push(1.5),apply('prone',1,1,'target')),onPass=[push(1.5)])],variant='sky')
    cast('岩石墙','stone_wall','blunt',[summon('stone_wall','SL',atCaster=False,bonuses=dict(MAX_HP='4*T'))],side='ground',template='SummonSpawn')

def astrologer(s):
    def add(name,key,steps=(),**kw):s.add(name,key,steps,tags_=['star'] if any(t in name for t in ('星','奥法')) else [],**kw)
    add('星辉飞弹','star_missiles',[spell(base='3*SL',autoHit=True)],capBonus='2*Q',segments=3)
    for n,k,v in [('星空加速术','stellar_haste','1+.05*SL+Q'),('高等群体加速术','greater_mass_haste','1+Q')]:
        add(n,k,[op('statusEdit',target='targets',statusId=sid('greater_slow')),apply('stellar_haste',v),op('modifyOrder',target='targets',delta=v)],side='ally',area=k=='greater_mass_haste')
    add('星辉枪','stellar_lance',[spell(1.2),conditional(dmg('2*SL','arcane','targets'),'SL >= 20')])
    for n,k,v,duration in [('缓慢术','slow','1+.1*SL*Q',3),('高等缓慢术','greater_slow','1+.1*SL*Q',2),('群体缓慢术','mass_slow','1+Q',3)]:
        add(n,k,[save('magic',op('statusEdit',target='target',statusId=sid('stellar_haste')),
            apply('greater_slow' if k=='greater_slow' else 'slow',v,duration,'target'),op('modifyOrder',target='target',delta='-('+v+')'))],capBonus='2*Q' if k=='mass_slow' else 0)
    lottery=op('randomBranch',branches=[dict(weight=w,steps=[dmg(f'({v}+2*Q)*SL','arcane')]) for w,v in [(50,6),(25,4),(20,3),(5,10)]])
    add('星辉落雨','star_rain',[save('magic',lottery)],area=True,variant='sky')
    for n,k,v,d in [('星空护盾','star_shield','SL',3),('群体星空护盾','mass_star_shield','.5*SL',2)]:
        add(n,k,[remove('star_shield','targets'),apply('star_shield',v,f'{d}+2*Q'),change('star_shield',f'4*{v}','targets','hp')],side='ally')
    add('群体转运术','mass_fortune',[apply('fortune',1)],side='ally',capBonus='2*Q')
    add('离奇换位','strange_swap',[save('magic',op('teleport',target='target',swap=True),bonus='SL*Q')],template='DashStrike')
    add('闪烁传送术','blink_step',[apply('blink_step','1+.05*SL+Q')],side='ally')
    add('乱流传送术','turbulent_blink',[save('magic',op('scatter',target='target',distance=6))],rangeBonus='3*Q',template='DashStrike')
    add('空间锚','spatial_anchor',[zone('spatial_anchor',radius=2.25,extraPositions=expr('2*Q'),attributes=dict(BLINK_BARRIER='strength'),nonInteractive=True)],side='ground',capBonus='2*Q',template='GroundZoneDecal')
    for n,k,v,turns,bonus in [('群体心智明晰','clarity','.2*SL',3,1),('群体非凡感知','perception','.2*SL',3,1),
        ('心灵觉醒','mind_awake','.2*SL','1+2*Q',0),('奥法武器','arcane_weapon','SL','3+2*Q',0),
        ('奥法护甲','arcane_armor','SL*(1+.5*Q)',3,0),('群体奥法武器','mass_arcane_weapon','.5*SL',3,2),
        ('群体奥法护甲','mass_arcane_armor','(.5+.25*Q)*SL',3,0)]:
        add(n,k,[apply(k.removeprefix('mass_'),v,turns)],side='ally',capBonus=f'{bonus}*Q' if bonus else 0)
    add('星空刻痕','star_inscription',[zone('star_inscription',turns='3+2*Q',castStats=stats(MAGIC_ACCURACY='2*strength',DEBUFF_MAGIC_ACCURACY='2*strength',SPELL_MP_DISCOUNT='strength'),castTags=['star'],anchor='caster')],template='GroundZoneDecal',atSelf=True)
    for n,k,mass in [('占卜术','divination',False),('群体占卜术','mass_divination',True)]:
        add(n,k,[dict(save('mental',apply('slow' if mass else 'greater_slow',2,3,'target'),bonus=0 if mass else '2*SL*Q'),
            onPass=[apply('fortune',1 if mass else 3,3,'target')])],capBonus='2*Q' if mass else 0)
    for n,tag in [('法杖研究家','staff'),('法典研究家','codex')]:
        add(n,tag+'_scholar',rule=dict(equipmentTag=tag,exclusiveSlot='focus',stats=stats(**group('MAGIC_ACCURACY DEBUFF_MAGIC_ACCURACY MAGIC_EVADE','SL')),
            levels=[dict(tag='star',add=expr('.1*SL*Q'),minLearned=2)]))

def necromancer(s):
    def add(n,k,steps=(),**kw):s.add(n,k,steps,element='shadow',**kw)
    add('亡灵之主','undead_lord',rule=dict(initialStatus=sid('death_lord'),initialStrength=expr('2*SL')))
    for n,k,level,count,bonus in [('唤起死尸','corpse','.25*SL','1+Q',{}),('唤起骷髅','skeleton','.25*SL','1+Q',{}),
        ('唤起亡者之手','dead_hand','1+.1*SL','3+2*Q',{}),('唤起新鲜死尸','fresh_corpse','.5*SL',1,{}),
        ('唤起肿胀死尸','bloated_corpse','.5*SL',1,dict(MAX_HP='6.5*Q')),('唤起骷髅剑士','bone_swordsman','.5*SL',1,dict(MELEE_ACCURACY='SL*Q',SLASH_DAMAGE_PCT='5*Q')),
        ('唤起骷髅弓箭手','bone_archer','.5*SL',1,dict(RANGED_ACCURACY='SL*Q',PIERCE_DAMAGE_PCT='5*Q'))]:
        add(n,'raise_'+k,[summon(k,level,count,bonuses=bonus,**({'immediateAt':20} if k=='fresh_corpse' else {}))],template='SummonSpawn',atSelf=True)
    for n,k,tag,count,bonus in [('呼唤死亡骑士','death_knight','corpse',2,dict(MAX_HP='4*SL')),
        ('呼唤骸骨巨蛇','bone_serpent','skeleton',2,dict(MAX_MP='4*SL')),
        ('显现君陵禁卫','tomb_guard','corpse',4,{**group('MELEE_ACCURACY MELEE_EVADE SLASH_DAMAGE','2*SL'),'DAMAGE_REDUCTION':'.1*Q'}),
        ('显现骸骨飞龙','bone_dragon','skeleton',4,{**group(acc,'2*SL'),'FLIGHT':'Q'})]:
        req=owned(tag,count)+(" and ownedCount(self,'elite_undead') == 0" if count==4 else '')
        add(n,k,[sacrifice(tag,count,'highest'),summon(k,'sacrificeLevel',duration='3+3*Q' if count==2 else None,bonuses=bonus)],atSelf=True,requires=req,template='SummonSpawn')
    for name,k in [('黑暗缠绕','dark_bind'),('黑暗术','darkness'),('冰冷黑暗','cold_darkness')]:s.copy(name,'v04.cleric.'+k)
    target="target.ownerId == self.id and hasTag(target,'undead')"
    add('亵渎缝合','profane_stitch',[sacrifice('undead',order='lowestHp',excludeTag='elite_undead',omitTarget=True),gain('hp','.75*sacrificeHp+2*SL*Q','target')],requires=target)
    add('吸血魔爪','vampiric_claw',[spell('.5+.1*Q','shadow'),save('body',gain('hp','lastDamage'))])
    add('掠夺活力','steal_vigor',[save('magic',apply('greater_slow',1,2,'target'),apply('stellar_haste',1,2,'self'),conditional(apply('slow',1,3,'target'),'SL >= 20'))])
    add('死亡殉爆','death_burst',[sacrifice('undead',order='selected'),op('radial',radius='4.5+1.5*Q',steps=[save('body',dmg('4*sacrificeLevel','shadow'),who='target')])],requires=target,template='GroundZoneDecal')
    add('荒芜之地','wasteland',[zone('wasteland',turns=5,element='waste',blockedElements=['holy','light','sunlight'],includeTags=['undead'],
        attributes={**group('MELEE_ACCURACY MELEE_EVADE SAVE_MAGIC SAVE_BODY '+phys,'strength'),'HP_REGEN':'5*Q'})],template='GroundZoneDecal')
    add('死者凝视','dead_gaze',[apply('marked',1),save('magic',apply('greater_slow','1+Q',1,'target'))])
    add('死气缠身','death_shroud',[apply('death_shroud','SL','3+2*Q')],requires=target)
    add('黑暗锐片','dark_shard',[spell('.6+.1*Q','shadow')])
    add('死亡换位','death_exchange',[dict(op='shareDamage',range=expr(3),fraction=expr(1),bonus=expr('.2-.1*Q'),guardianTag='undead')],
        rule=reaction('v04.necromancer.death_exchange','pre:damage',"self.id == target.id and "+owned('undead'),'self'))

