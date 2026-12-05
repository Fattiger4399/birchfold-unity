"""Compile M2 workbook identities into the same instructions used by chapter one and M1."""
import re
from v04_dsl import (R,tags,expr,op,stats,group,phys,acc,ele,sid,has,val,trigger,status,apply,remove,change,dmg,push,move,gain,save,conditional,invoke,use_item,rank_stats,master,zone)

ROSTERS={
 'paladin':('圣骑士','剑术专精 重型近战专精 斧类专精 锤类专精 重型盾牌专精 重甲专精 神圣斩击 正义烙印 审判冲锋 裁决祷言 圣光之眷 神裁之道 至圣光环 天赐疗愈 驱逐邪恶 斥退死灵 虔诚祷言 高贵精神 神圣之道 天堂坚韧 守护光环 圣光投枪 纯净之视 不屈之魂 激励前行 近战格挡',
 'sword_mastery heavy_melee_mastery axe_mastery hammer_mastery heavy_shield_mastery heavy_armor sacred_slash righteous_brand judgment_charge verdict_prayer light_favor judgment_path sacred_aura divine_healing banish_evil repel_undead devotion noble_spirit dominion_path heavenly_resilience guardian_aura holy_javelin pure_sight indomitable_soul rally_advance melee_parry','sword shield armor amulet'),
 'rogue':('盗贼','潜行 偷袭 潜影步 暗中标记 淬影剑刃 看穿阴影 暗中一击 潜行专精 撕开血管 残忍突刺 抵近射击 撕裂标记 流血追击 大出血 快速瞄准 手枪射击 闪避专精 轻甲专精 暗中包扎 剑术专精 匕首专精 手枪专精',
 'stealth ambush shadow_step covert_mark shadow_blade pierce_shadows covert_strike stealth_mastery open_vein cruel_thrust retreating_strike tearing_mark bleed_pursuit hemorrhage quick_aim pistol_shot evasion light_armor field_dressing sword_mastery dagger_mastery pistol_mastery','dagger pistol leather'),
 'hunter':('猎人','剑术专精 刀类专精 轻甲专精 闪避专精 近战格挡 副手快攻 双武器攻击 剑刃风暴 猎豹猛扑 双武器专精 弓箭专精 猎手弓术 猛力射击 极速连射 鹰之眼 弓身猛击 荆棘大地 自然疗愈 坚韧树肤 穿林步 犀牛之力 豪猪之体 豹猫之敏 速生灌木',
 'sword_mastery saber_mastery light_armor evasion melee_parry offhand_strike dual_attack blade_storm cheetah_pounce dual_mastery bow_mastery hunter_archery power_shot rapid_volley eagle_eye bow_bash thorn_field natural_healing barkskin forest_stride rhino_strength porcupine_vigor ocelot_agility quick_thicket','sword side_saber bow leather'),
 'scholar':('学者','卷轴施法专精 长程卷轴施法 广谱卷轴施法 强效卷轴施法 魔法理论实践 战斗理论实践 诵读经典 战斗建议 即时指点 协助施法 引导魔力 速阅书籍 试探性打击 加速术 奥法飞弹 坚定话语 表里焕新 观察行动 解析战术 弱点发觉 破除抵抗 协助给药 实验性使用 量身定做',
 'scroll_mastery long_scroll broad_scroll potent_scroll magic_theory combat_theory recite_classic combat_advice instant_guidance spell_assist channel_mana speed_read probing_strike haste arcane_missiles steadfast_words renewal observe analyze_tactics expose_weakness break_resistance administer experimental_use tailor','staff sword sample arcane_scroll ice_scroll arcane_book tactics_book')
}
SAVES='SAVE_MAGIC SAVE_MENTAL SAVE_BODY SAVE_ENVIRONMENT'
DEBUFF='DEBUFF_MAGIC_ACCURACY DEBUFF_MENTAL_ACCURACY DEBUFF_BODY_ACCURACY'
DEF=phys+' '+ele+' SHADOW_DEFENSE HOLY_DEFENSE ARCANE_DEFENSE'
EVADES='MAGIC_EVADE MELEE_EVADE RANGED_EVADE'
EVIL="(hasTag(target,'evil') or hasTag(target,'undead'))"
MARK=has('marked')
BLEED=f"({has('bleed')} or {has('arterial_bleed')})"
CUT="(weaponType == 'slash' or weaponType == 'pierce')"
ACTOR='self.id == ctx.sourceId'
MARTIAL="(hasTag(skill,'melee') or hasTag(skill,'ranged') or hasTag(skill,'tactics'))"
MAGIC="(hasTag(skill,'magic') or hasTag(skill,'nature') or hasTag(skill,'divine'))"

def mark(who='target',amount=1):
    return apply('marked',amount,3,who,accumulate=True)
def spend(k='marked',amount=1,who='target',when=None):
    step=op('consumeStatus',target=who,statusId=sid(k),amount=amount,independent=True)
    return conditional(step,when) if when else step
def study(k,delta):return op('adjustPractice',target='self',statusId=sid(k),delta=delta)
def increase(tag,value):return dict(tag=tag,add=expr(value))
def retreat(distance):return op('move',target='self',direction='back',distance=distance,independent=True)
def reveal(marked=False):
    steps=[op('removeStatus',target='target',tag='concealment')]
    return steps+[mark()] if marked else steps
def setup():
    tags.update(['divine','nature','tactics','concealment','break_on_move','stealth_safe','ambush','stealth_school','banishment','judgment','dominion','melee','ranged','magic','corrupted'])
    for k in ['stealth','hide']:R['statuses'][sid(k)]['tags'].append('concealment')
    st=R['statuses'][sid('stealth')]
    st['tags'].append('break_on_move')
    st['triggers']=[trigger('post:skill',[remove('stealth')],ACTOR+" and not hasTag(skill,'stealth_safe')"),trigger('post:damage',[remove('stealth')],'self.id == ctx.targetId and ctx.final > 0')]
    R['skills']['v04.cleric.shadow_cloak']['tags'].append('stealth_safe')
    R['statuses'][sid('root')]['blockedStat']='ROOT_IMMUNITY'
    status('arterial_bleed','流血',triggers=[trigger('on:roundStart',[dict(dmg('strength','slash','self'),unmitigated=True)])],negative=True)
    status('scroll_mastery','卷轴施法专精',dict(SCROLL_DISCOUNT='SL*(1+.5*T)'),flags=['noCleanse'])
    status('brand','正义烙印',dict(HOLY_DEFENSE_PCT='-50-10*T'),negative=True)
    status('verdict','裁决祷言',dict(HOLY_DAMAGE_MULTIPLIER='strength/100'))
    status('favor','圣光之眷',group(acc+' EVADE '+SAVES,'2*strength'))
    status('divine_healing','天赐疗愈',triggers=[trigger('on:roundStart',[gain('hp','strength')])])
    status('devotion','虔诚祷言',group(DEBUFF,'2*strength'))
    R['statuses'][sid('devotion')]['levels']=[increase('banishment','.5*strength*T')]
    status('resilience','天堂坚韧',dict(EVIL_REDUCTION=.1),flags=['noCleanse'])
    status('indomitable','不屈之魂',flags=['noCleanse'],triggers=[trigger('pre:defeat',[gain('hp','self.maxHp*(.1+.005*SL*T)'),remove('indomitable'),op('cancel')])])
    status('rally','激励前行',dict(DAMAGE_REDUCTION='.2+.1*T'))
    status('sight','纯净之视',dict(DEBUFF_MAGIC_ACCURACY='strength'))
    status('shadow_edge','淬影剑刃',triggers=[trigger('post:damage',[dmg('ctx.rawDamage*.005*SL','shadow'),spend('shadow_edge',who='self')],ACTOR+" and hasTag(skill,'ambush') and (hasTag(skill,'melee') and ctx.damageType != 'shadow')")])
    status('natural_healing','自然疗愈',group('SAVE_BODY SAVE_MENTAL','2*strength'),[trigger('on:roundStart',[gain('hp','2*strength')])])
    status('barkskin','坚韧树肤',{**group(phys+' ICE_DEFENSE LIGHTNING_DEFENSE','2*strength'),'FIRE_DEFENSE':'-2*strength'})
    status('forest_stride','穿林步',dict(MOVE_METERS=3,SAVE_ENVIRONMENT='2*strength',ROOT_IMMUNITY=1))
    for k,title,attr in [('rhino_strength','犀牛之力','STR'),('porcupine_vigor','豪猪之体','CON'),('ocelot_agility','豹猫之敏','AGI'),('steadfast_words','坚定话语','WIL'),('renewal','表里焕新','CHA')]:
        status(k,title,{attr:'2+.5*strength'})
    for k,title,attributes,condition in [('magic_theory','魔法理论实践',dict(MAGIC_ACCURACY='2*strength'),MAGIC),('combat_theory','战斗理论实践',group('MELEE_ACCURACY RANGED_ACCURACY','strength'),MARTIAL)]:
        status(k,title,attributes,[trigger('post:skill',[study(k,'.1*castLevel')],ACTOR+' and '+condition)],flags=['noCleanse'])
        R['statuses'][sid(k)]['values']['strength']['min']=0
        R['statuses'][sid(k)]['values']['levelValue']=dict(initial=1,min=0)
    for k,title,school in [('combat_advice','战斗建议',['melee','ranged']),('instant_guidance','即时指点',['melee','ranged']),('spell_assist','协助施法',['magic','nature','divine'])]:
        status(k,title)
        R['statuses'][sid(k)]['levels']=[dict(anyTags=school,add=expr('2*strength' if k=='instant_guidance' else 'strength'))]
    R['statuses'][sid('instant_guidance')]['triggers']=[trigger('post:skill',[remove('instant_guidance')],ACTOR+" and (hasTag(skill,'melee') or hasTag(skill,'ranged'))")]
    status('channel_mana','引导魔力',dict(MP_DISCOUNT='4*strength'))
    status('observe','观察行动',flags=['noCleanse'])
    status('analyze_tactics','解析战术',group(acc+' '+DEBUFF,'-5*strength'),negative=True)
    status('expose_weakness','弱点发觉',{**group(phys+' '+ele+' SHADOW_DEFENSE HOLY_DEFENSE','-5*strength'),'DAMAGE_REDUCTION':'-.05*T'},negative=True)
    status('break_resistance','破除抵抗',group(SAVES+' '+EVADES,'-5*strength'),negative=True)
    status('tailor','量身定做',group(acc+' '+EVADES+' '+DEBUFF+' DEBUFF_ENVIRONMENT_ACCURACY '+SAVES,'5*strength'))
    use_item('dagger','weapon',['dagger','main_blade'],11,'pierce')
    use_item('side_saber','offhand',['saber','off_blade'],10,'slash')
    R['items']['v04.item.sword']['tags'].append('main_blade')
    for key,skill,level in [('arcane_scroll','v04.scholar.arcane_missiles',12),('ice_scroll','v04.mage.ice_arrow',10)]:
        use_item(key,'pocket',['scroll','attack_scroll'],uses=6,steps=[op('castSkill',skillId=skill,target='targets')],castRange=9,castRadius=1.5,castMp=24,level=level)
    R['items']['v04.item.scroll']['tags'].append('revival')
    R['skills']['v04.common.scroll']['steps'][0]['tag']='revival'
    for k,school,level,step in [('arcane_book','magic',8,gain('mp',8,'target')),('tactics_book','melee',10,apply('aim',5,1,'target'))]:
        use_item(k,'pocket',['book',school],steps=[step,*([save('mental',apply('dazzled',1,1,'target'),who='target')] if school=='magic' else []),study('magic_theory' if school=='magic' else 'combat_theory','itemLevel*studyFactor')],level=level)
    use_item('sample','pocket',['consumable'],uses=6,steps=[dmg('2*SL','fire'),apply('burn',2,3,'target')])
    for k in ('pistol','bow','knife','rifle','cannon'):R['items']['v04.item.'+k]['tags'].append('ranged_weapon')
    for item in R['items'].values():
        if item.get('consumable') and 'consumable' not in item['tags']:item['tags'].append('consumable')
    R['items']['v04.item.grenade']['useSteps']=[conditional(dmg('2*SL','fire'),'redirectItem')]
    tags.add('ranged_weapon')
    tags.update(['main_blade','off_blade','revival'])
    for k,title in zip('dagger side_saber arcane_scroll ice_scroll arcane_book tactics_book sample'.split(),'匕首 副手弯刀 飞弹卷轴 寒冰卷轴 奥术典籍 战术典籍 实验火剂'.split()):
        R['texts']['v04.item.'+k]=title

def build(cls,key,row,d):
    name=d['技能名称']; active=d.get('主动效果',''); passive=d.get('技能被动效果','')
    cost=d.get('主动效果消耗','主要动作' if active else '')
    kind='magic' if cls in ('paladin','scholar') else 'melee'
    side={'自身':'self','盟友':'ally','盟友，自身':'ally','全部':'all','全体':'all','敌人':'enemy'}.get(d.get('目标类型'),'enemy' if active else 'self')
    cells=float(d.get('主动效果射程',8));cap=int(d.get('最大可选目标数',1));bonus=0
    element='holy' if cls=='paladin' else 'arcane' if cls=='scholar' else 'slash'
    template='SelfAllyAura' if side in ('ally','self') or not active else 'ProjectileBeamSky' if kind=='magic' else 'MeleeSlash'
    variant='aura' if template=='SelfAllyAura' else 'bolt' if kind=='magic' else 'slash'
    segments=1;steps=[];rule=None;spec={};traits=set()
    def weapon(slot='weapon',tag=None):steps.append(invoke(slot,tag))
    def buff(k,strength='SL',duration=3,who='target'):steps.append(apply(k,strength,duration,who))
    def requires(condition):spec['requires']=expr(condition)
    def hit(scale=1,precision=1,flat=None,el=None,extra=0,**kw):
        nonlocal element
        if el:element=el
        attrs={'力量':'STR','敏捷':'AGI','感知':'PER','意志':'WIL','智力':'INT','体质':'CON','魅力':'CHA'}
        def attr(prefix,default):
            a=attrs.get(d.get(prefix+'主属性'),default);b=attrs.get(d.get(prefix+'副属性'),a)
            return f'({a}*2+{b})/3'
        base=flat if flat is not None else 'weaponDamage+SL+'+attr('伤害','STR')
        step=dict(op='attack',target='targets',damageType=el or element,useWeaponType=not el,attackKind=kind,damageFormula='v04.bucket',precisionFormula='v04.bucket',evadeFormula='v04.bucket',
            damageBase=expr(f'({base})+typedDamage+ATTACK_DAMAGE+({extra})'),damageScale=expr(scale),
            precisionBase=expr(f'HIT_CHANCE+({kind.upper()}_ACCURACY+{attr("精准","AGI")}*.2)/100'),accuracyScale=expr(f'({precision})*(1+PRECISION_MOD/100)'),
            evadeBase=expr(f'(EVADE+{kind.upper()}_EVADE)/100'),**kw)
        steps.append(step);traits.update([kind+'_attack','attack']);return step
    def dash(distance):
        nonlocal template,variant
        steps.append(move(distance));template='DashStrike';variant='afterimage'
    def area(k,**opts):
        nonlocal template,variant
        steps.append(zone(k,**opts));template='GroundZoneDecal';variant='rune'
    mastery=key.removesuffix('_mastery')
    if mastery in ('sword','heavy_melee','axe','hammer','saber','dagger','pistol','bow') and key.endswith('_mastery'):
        rule=master(mastery,'ranged' if mastery in ('pistol','bow') else 'melee')
    elif key in ('heavy_armor','light_armor','heavy_shield_mastery'):
        tag='heavy_shield' if key=='heavy_shield_mastery' else key
        extra=group('FIRE_RESIST_PCT ICE_RESIST_PCT LIGHTNING_RESIST_PCT','5*T') if tag=='heavy_shield' else group('BLUNT_RESIST_PCT PIERCE_RESIST_PCT SLASH_RESIST_PCT','5*T') if tag=='heavy_armor' else dict(MOVE_METERS='1.5*T')
        rule=dict(equipmentTag=tag,**rank_stats(**{**group(phys,'SL'),**extra}))
        if tag=='heavy_shield':
            kind='melee';template='MeleeSlash';variant='impact';weapon('offhand','shield');hit(flat='2*SL',el='blunt');steps.append(save('body',push('1.5+1.5*T')))
    elif key in ('evasion','melee_parry'):rule=rank_stats(**{'EVADE' if key=='evasion' else 'MELEE_EVADE':'(2+T)*SL'})
    elif cls=='paladin':
        traits.update(['divine','judgment' if row<=13 else 'dominion'])
        if d.get('调用物品')=='法器':steps.append(invoke('focus',optional=True))
        if key in ('sacred_slash','judgment_charge'):
            kind='melee';weapon()
            if key=='judgment_charge':dash(6);hit(.8)
            else:
                template='MeleeSlash';variant='slash';hit(splitDamage=dict(type='holy',fraction=.25))
            steps.append(conditional(dmg('4*SL' if key=='judgment_charge' else '(2+2*T)*SL','holy'),EVIL))
            if key=='judgment_charge':steps.append(conditional(save('body',push(3)),EVIL+' and SL >= 10'))
        elif key=='righteous_brand':steps.append(save('magic',apply('brand',who='target')))
        elif key=='verdict_prayer':steps.append(mark());buff('verdict',duration='1+2*T',who='self')
        elif key=='light_favor':
            buff('favor');steps.append(conditional(op('statusEdit',target='self',tag='debuff',levelLimit='SL'),'SL >= 10'))
        elif key in ('judgment_path','dominion_path'):
            rule=dict(levels=[increase('judgment' if key=='judgment_path' else 'dominion','.25*SL' if key=='judgment_path' else '(.25+.15*T)*SL')])
            if key=='judgment_path':rule.update(rank_stats(HOLY_DAMAGE_MULTIPLIER='.1*T'))
        elif key in ('sacred_aura','guardian_aura'):
            side='self';sacred=key=='sacred_aura'
            opts=dict(onTick=[gain('hp','strength','targets')]) if sacred else dict(ownerStats=stats(**group(phys,'strength*T')))
            area(key,radius='9+3*T' if sacred else 6,attributes=group(SAVES if sacred else DEF,'strength'),side='ally',anchor='caster',nonInteractive=True,followsOwner=True,permanent=True,**opts)
        elif key=='divine_healing':steps.append(gain('hp','(2+2*T)*SL','target'));buff('divine_healing');variant='heal'
        elif key in ('banish_evil','repel_undead'):
            evil=key=='banish_evil';traits.add('banishment');requires("hasTag(target,'"+('evil' if evil else 'undead')+"')")
            power=f"({'4+2*T' if evil else '3+T'})*SL*(1.2 if {MARK} else 1)"
            steps.append(save('mental' if evil else 'body',push('3+3*T') if evil else dmg(power,'pierce'),dmg(power,'holy'),spend()))
        elif key=='devotion':buff(key)
        elif key=='noble_spirit':rule=rank_stats(**group(SAVES,'(2+T)*SL'))
        elif key=='heavenly_resilience':rule=dict(initialStatus=sid('resilience'))
        elif key=='holy_javelin':
            hit(f'1.2 if {MARK} and SL >= 10 else 1',flat=f'(6 if {EVIL} else 4)*SL',el='holy');steps.append(spend(when='SL >= 10'))
        elif key=='pure_sight':
            traits.add('reveal');spec.update(casterCentered=True,radiusBonus=expr('3*T'));buff('sight',0,1,'self')
            steps.append(conditional(save('magic',*reveal(True)), "hasFlag(target,'hidden')"))
        elif key=='indomitable_soul':rule=dict(initialStatus=sid('indomitable'))
        elif key=='rally_advance':
            requires('formationDepth >= 6');dash('min(6,formationDepth)');steps[-1]['if']=expr('SL<10')
            steps.append(conditional(op('teleport',target='self',distance='formationDepth'),'SL>=10'))
            steps.append(mark('self'));buff('rally',duration=1)
    elif cls=='rogue':
        safe=key in ('stealth','shadow_step','covert_mark','shadow_blade','pierce_shadows','covert_strike','field_dressing')
        if safe:traits.add('stealth_safe')
        if row<=9:traits.add('stealth_school')
        if 3<=row<=8:requires(has('stealth','self'))
        if key=='stealth':steps.append(retreat(6));buff('stealth',duration='3+2*T');element='shadow'
        elif key=='shadow_step':
            spec['aimedMove']=True;side='ground';cells=3;dash('min(3+1.5*T,aimDistance)')
        elif key=='covert_mark':steps.append(mark(amount='1+T'));element='shadow';template='SelfAllyAura'
        elif key=='shadow_blade':buff('shadow_edge','1+2*T',1);element='shadow'
        elif key=='pierce_shadows':
            traits.add('reveal');steps.append(conditional(save('mental',*reveal(),bonus='2*SL*T'),"hasFlag(target,'hidden')"))
        elif key=='stealth_mastery':rule=dict(levels=[increase('stealth_school','.25*SL')],**rank_stats(HIDDEN_ACCURACY='2*SL*T'))
        elif key in ('ambush','covert_strike'):
            traits.add('ambush');weapon()
            stealth_mult=f"(1+{val('stealth','self')}/100)"
            if key=='ambush':
                dash(6);hit(f'(1.3+.005*SL)*{stealth_mult}',critScale=expr(f'.2 if {MARK} else .1'),critFactor=expr(f'1.5 if {MARK} and SL>=10 else 1'));steps.append(spend());steps.append(conditional(mark('self'),"weaponRanged"))
            else:
                hit(f'(.9 if {MARK} else .75)*{stealth_mult}');steps.extend([spend(),conditional(mark(),'SL >= 10')])
        elif key in ('open_vein','tearing_mark','bleed_pursuit','hemorrhage','cruel_thrust','retreating_strike'):
            weapon()
            if key=='open_vein':hit(f'(1 if {BLEED} and SL>=10 else .9) if {CUT} else .75');steps.append(save('body',apply('arterial_bleed','SL',3,'target',accumulate=True)))
            elif key=='tearing_mark':hit(.5);steps.extend([mark(),save('body',apply('arterial_bleed','(1+T)*SL',3,'target',accumulate=True))])
            elif key=='bleed_pursuit':
                hit();hit(.6)['if']=expr(BLEED);steps.append(conditional(save('body',apply('arterial_bleed','.5*SL',3,'target',accumulate=True)),BLEED+' and SL >= 10'));segments=2
            elif key=='hemorrhage':requires(BLEED);hit(.5);steps.extend([dmg(f"({val('bleed')}+{val('arterial_bleed')})*(3+2*T)",'slash'),remove('bleed','target'),remove('arterial_bleed','target')])
            elif key=='cruel_thrust':dash(6);hit(f'1.2 if {CUT} and SL>=10 else 1',f'1.5 if {MARK} else 1');steps.append(spend())
            else:requires('formationDepth<=1.5');hit(.75,critScale=expr(f'.2 if {MARK} and SL>=10 else 0'));steps.extend([spend(when='SL>=10'),retreat(6)])
        elif key=='quick_aim':buff('steady_aim','(1+T)*SL',1,'self');steps.append(mark())
        elif key=='pistol_shot':
            kind='ranged';element='pierce';template='ProjectileBeamSky';variant='bullet';weapon(tag='pistol');hit('.5+.05*T')
        elif key=='field_dressing':
            requires('formationDepth>=6');steps.append(gain('hp','self.maxHp*.02+(1+T)*SL'))
            for k in ('bleed','arterial_bleed'):steps.append(change(k,'-'+val(k,'self')+'*.5'))
            depleted=f"{val('bleed','self')}+{val('arterial_bleed','self')} <= 1"
            steps.extend([conditional(remove(k),depleted) for k in ('bleed','arterial_bleed')])
    elif cls=='hunter':
        if key in ('dual_attack','offhand_strike','blade_storm','cheetah_pounce'):
            if key=='cheetah_pounce':dash(6)
            if key!='offhand_strike':
                weapon(tag='main_blade');s=hit(.5 if key=='cheetah_pounce' else 1)
                if key=='blade_storm':
                    s['if']=expr('targetIndex == 0 or (SL>=10 and targetIndex==2)');s['damageScale']=expr('.4 if targetIndex==2 else 1')
            weapon('offhand','off_blade')
            scale={'dual_attack':'.5+.1*T','offhand_strike':'.7+.1*T','cheetah_pounce':'.25+.1*T','blade_storm':'.2 if targetIndex==3 else 1'}[key]
            s=hit(scale)
            if key=='blade_storm':
                cap=2;bonus=2;spec['casterCentered']=True;s['if']=expr('targetIndex==1 or (SL>=10 and targetIndex==3)');variant='sweep'
            segments=1 if key=='offhand_strike' else 2
        elif key=='dual_mastery':rule=dict(equipmentTags=['main_blade','off_blade'],**rank_stats(DUAL_DAMAGE='SL',OFFHAND_ACCURACY='2*SL*T'))
        elif key in ('hunter_archery','power_shot','rapid_volley','bow_bash'):
            kind='melee' if key=='bow_bash' else 'ranged';weapon(tag='bow');element='pierce';template='ProjectileBeamSky';variant='bolt'
            if key=='hunter_archery':hit(f'1.2 if {MARK} else 1','1.2 if SL>=10 and distance(self,target)>=6 else 1');steps.append(spend())
            elif key=='power_shot':hit(f'1.3 if {MARK} else 1.2',.5,extra='2*SL*T if distance(self,target)<=4.5 else 0');steps.extend([spend(),retreat(1.5)])
            elif key=='rapid_volley':cap=4;bonus=2;hit('.5-.1*T',independent=True);segments=4
            else:
                cells=4;template='MeleeSlash';variant='impact';hit(flat='4*SL',el='blunt');steps.append(save('body',push(1.5),who='target'))
                steps.append(conditional(retreat(1.5),'SL>=10 and lastDisplacement<.01'))
        elif key=='eagle_eye':traits.add('reveal');cap=4;bonus=2;steps.append(conditional(save('mental',*reveal(True)),"hasFlag(target,'hidden')"));template='GroundZoneDecal';variant='rune'
        elif key in ('thorn_field','quick_thicket'):
            side='ground';element='pierce';traits.add('nature')
            if key=='thorn_field':
                trap=[save('environment',dmg('strength','pierce'),apply('root',1,1,'target'))]
                area(key,power='(1+.5*T)*SL',radius=2.25,element='thorns',blockedBy='fire',strictLevel=True,onEnter=trap,onExit=trap,onTick=trap)
            else:area(key,radius=2.25,turns='3+2*T',attributes=dict(MELEE_EVADE='strength',RANGED_EVADE='2*strength'),emptyOnly=True,emptyGround=True,destroyedBy='fire')
        else:
            side='self' if key=='forest_stride' else 'ally';template='SelfAllyAura';variant='heal' if key=='natural_healing' else 'aura';traits.add('nature')
            buff(key,duration='2+2*T' if key=='forest_stride' else '3+2*T')
            if key=='forest_stride':steps.append(remove('root'))
    elif cls=='scholar':
        kind='tactics'
        if key=='scroll_mastery':rule=dict(initialStatus=sid('scroll_mastery'))
        elif key in ('long_scroll','broad_scroll','potent_scroll'):
            kind='magic';weapon('pocket','attack_scroll');spec['itemCast']={'tag':'scroll'}
            if key=='long_scroll':spec['itemCast']['rangeBonus']=expr('1.5*(2+(1+.1*SL)*T)')
            if key=='broad_scroll':spec['itemCast'].update(extraTargets=expr('1+T'),levelFactor=expr('.75-.1*T'))
            if key=='potent_scroll':spec['itemCast'].update(levelFactor=expr('1.1+.005*SL'),mpFactor=expr('1.5+.02*SL-.2*T'))
        elif key in ('combat_theory','magic_theory'):rule=dict(initialStatus=sid(key),levelStatus=sid(key),fixedLevel=True)
        elif key in ('recite_classic','speed_read'):
            steps.append(dict(invoke('pocket','book'),random=key=='speed_read'))
            spec['itemCast']=dict(tag='book',studyFactor=expr(.75 if key=='speed_read' else .5))
            if key=='speed_read':spec['itemCast']['forceSaveFail']=expr('SL < 10')
            else:spec['rangeBonus']=expr('1.5*(1+.1*SL)*T')
        elif key in ('combat_advice','instant_guidance','spell_assist','channel_mana'):
            theory='combat_theory' if key in ('combat_advice','instant_guidance') else 'magic_theory'
            amount='(.5+.1*T)*SL'
            requires(f"skillLevelOf(self,'v04.scholar.{theory}') >= SL")
            buff(key,amount if theory=='combat_theory' else '.5*SL',3 if key=='combat_advice' else 1 if key=='instant_guidance' else '1+T')
            steps.append(study(theory,'-'+amount))
        elif key=='probing_strike':
            kind='melee';template='MeleeSlash';variant='slash';element='slash';weapon();hit(.8);steps.append(conditional(study('combat_theory','(.25+.15*T)*SL'),"hitTarget"))
        elif key in ('haste','steadfast_words','renewal','arcane_missiles'):
            kind='magic';steps.append(invoke('focus',optional=True))
            if key=='arcane_missiles':hit(flat='(2+.5*T)*SL',el='arcane',autoHit=True);segments=4;variant='homing'
            else:buff(key,'1+.1*SL*T' if key=='haste' else 'SL',3 if key=='haste' else '3+2*T')
        elif key=='observe':buff('observe',f"1+T+.1*SL+(2 if {has('observe')} else 0)")
        elif key in ('analyze_tactics','expose_weakness','break_resistance'):
            requires(val('observe')+' >= 2');v='1+.1*SL'
            steps.append(save('mental' if key=='analyze_tactics' else 'body',spend('observe',v),apply(key,v,2 if key=='expose_weakness' else '3+2*T','target'),mark()))
        elif key in ('administer','experimental_use'):
            requires(val('observe')+' >= 2');spec['rangeBonus']=expr('3*T');item='potion' if key=='administer' else 'consumable';weapon('pocket',item)
            spec['itemCast']=dict(tag=item,redirectSelf=True)
            if key=='experimental_use':spec['itemCast'].update(damageFactor=expr(.5),debuffDuration=expr(1))
            steps.append(change('observe','.25*SL','target'))
        elif key=='tailor':
            requires(val('observe')+' >= SL');buff(key,duration='3+2*T');steps.append(spend('observe','SL'))
    if active and not steps or not active and not rule:raise ValueError((cls,key,name))
    if cls=='hunter' and 'nature' in traits:kind='nature'
    if cls=='rogue' and key in ('covert_mark','shadow_step','field_dressing','quick_aim','shadow_blade','stealth','pierce_shadows'):kind='tactics'
    if key=='quick_thicket':template='SummonSpawn';variant='growth'
    if key in ('ambush','probing_strike'):
        spec['adaptiveWeapon']=True
        for step in (s for s in steps if s['op']=='attack'):
            step['precisionBase']=expr('HIT_CHANCE+((RANGED_ACCURACY if weaponRanged else MELEE_ACCURACY)+AGI*.2)/100')
            step['evadeBase']=expr('(EVADE+(RANGED_EVADE if weaponRanged else MELEE_EVADE))/100')
    if key in ('rally_advance','field_dressing','retreating_strike'):traits.add('formation')
    if key in ('pure_sight','eagle_eye','pierce_shadows'):spec['targetFilter']=expr("hasFlag(target,'hidden')")
    if active:traits.add(kind)
    tags.update(traits)
    if side!='ground':spec['targetSide']=side
    if '主要' in cost and '次要' in cost:spec['secondaryCost']=1
    if rule:spec['passiveRule']=rule
    mp=re.search(r'(\d*)SL点MP',cost)
    if mp:spec['mpPerLevel']=int(mp.group(1) or 1)
    shape='Circle' if cap>1 or side=='ground' else 'Melee' if side=='enemy' and kind=='melee' else 'Single'
    if shape=='Circle':spec['radius']=cells*1.5 if spec.get('casterCentered') else 1.5*max(1,cap**.5)
    code='v04.'+cls+'.'+key
    R['skills'][code]=dict(id=code,skill_code=code,textKey=code,source={'sheet':ROSTERS[cls][0]+'技能表','row':row,**d},
        enabled=bool(active),tags=sorted(traits),range=cells*1.5,shape=shape,trajectory='Linear',actionKind='secondary' if '次要' in cost and '主要' not in cost else 'primary',actionCost=int(bool(active)),mpCost=0,
        maxTargets=expr(f'{cap}+{bonus}*T'),presentationId=code,recipe=dict(template=template,element=element,variant=variant,segments=segments),steps=steps,**spec)
    R['texts'][code]=name;R['texts'][code+'.description']='\n'.join(filter(None,[passive,active]))
    return code

def add_m2(sheets,baseline,common):
    setup()
    for cls,(label,titles,keys,gear) in ROSTERS.items():
        source=sheets[label+'技能表'];mapping=dict(zip(titles.split(),keys.split(),strict=True))
        if len(source)!=len(mapping) or set(mapping)!={d['技能名称'] for _,d in source}:raise ValueError(label+' identities changed')
        skills=[build(cls,mapping[d['技能名称']],row,d) for row,d in source]
        panel=dict(R['units']['v04.class.warrior']['stats'],CHA=14,DUAL_DAMAGE=0,OFFHAND_ACCURACY=0)
        equipped=gear.split()+['gloves','boots','potion','ward','scroll','grenade']
        code='v04.class.'+cls
        R['units'][code]=dict(id=code,collisionRadius=.4,stats=panel,skills=skills+common,presets=[],equipment=[dict(itemId='v04.item.'+k,**({'count':6} if R['items']['v04.item.'+k].get('consumable') else {})) for k in equipped])
        R['texts'][code]=label
    target='v04.unit.proving_target'
    R['units'][target]=dict(id=target,collisionRadius=.4,stats=dict(baseline,MAX_HP=1000,INITIATIVE=0),skills=[],presets=[],tags=['evil','undead','corrupted'])
    R['texts'][target]='腐化亡灵靶'
    R['tags']=sorted(tags)
