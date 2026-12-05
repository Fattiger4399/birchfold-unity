import re, zipfile, xml.etree.ElementTree as E, json
from pathlib import Path
import ast, sys
workbook=Path(sys.argv[1]) if len(sys.argv)>1 else Path(r'C:\woe\设计表\V0.4\职业设计表.xlsx')
def read_sheets(path):
    with zipfile.ZipFile(path) as z:
        root=lambda file:E.fromstring(z.read(file))
        strings=[''.join(si.itertext()) for si in root('xl/sharedStrings.xml')]
        rel={r.get('Id'):r.get('Target') for r in root('xl/_rels/workbook.xml.rels')}
        for sheet in root('xl/workbook.xml').findall('.//{*}sheet'):
            rid=sheet.get('{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id')
            rows=[]
            for row in root('xl/'+rel[rid]).findall('.//{*}sheetData/{*}row'):
                cells={}
                for c in row.findall('{*}c'):
                    v=c.findtext('{*}v')
                    if v is not None:
                        cells[re.match('[A-Z]+',c.get('r')).group()]=strings[int(v)].strip() if c.get('t')=='s' else v
                if row.get('r')=='1': headers=cells
                elif cells: rows.append((int(row.get('r')), {headers[k]:v for k,v in cells.items() if k in headers}))
            yield sheet.get('name'),rows

sheets=dict(read_sheets(workbook))
project=Path(__file__).resolve().parents[5]
output=project/'Assets/_Project/CombatData/V04Roster/Resources/V04Roster/Roster.json'
classes=['common','warrior','mage','cleric','marksman']
labels=['通用','战士','法师','牧师','射手']
codes=[
'melee_attack ranged_attack unarmed move potion scroll pocket end_turn end_fast end_slow vigilance survey',
'multi_attack whirlwind mighty_blow charge power_charge precision_charge keen_charge sword_mastery heavy_melee_mastery axe_mastery hammer_mastery polearm_mastery toughness shield_mastery heavy_shield_mastery light_armor heavy_armor riposte_guard defensive_stance fear_strike demoralize dread_combo terror_rush fear_source offensive_stance seismic_bash roll_with_blow bloodied_fighter bow_mastery firearm_mastery throwing_mastery melee_parry ready_offense heavy_offense waiting_offense',
'staff_mastery codex_mastery staff_strike arcane_missiles arcane_lance arcane_inscription missile_domain arcane_blast greater_haste mass_haste frost_ground ice_arrow ice_lance ice_wall ice_armor ice_sword freezing_rain blizzard flame_ground fireball flame_burst flame_cloak flame_sword mantle_magma fortune teleport swap mirror_image clarity perception',
'amulet_mastery staff_mastery heal mass_heal quick_heal life_surge restore holy_judgment holy_ward light sunlight radiant_cloak glitterdust radiant_presence dark_bind darkness cold_darkness dark_will evil_twist uncanny_heal shadow_cloak erosion mass_erosion lasting_erosion curse dark_presence hammer_mastery',
'firearm_mastery pistol_mastery heavy_fire_mastery throwing_mastery magazine magazine_shot quick_reload overload_reload quick_draw gun_bash steady_aim aim weakpoint_shot armor_piercer sniper_hide long_shot hidden_shot flare flashbang smoke close_shot advancing_shot']
# Explicit, stable workbook identities make an inserted or moved row fail the build.
expected=[
'近战武器攻击 远程武器攻击 徒手打击 移动 使用药水 使用卷轴 使用口袋物品 结束回合 结束快速阶段 结束慢速阶段 战斗警戒 考量环境',
'多重攻击 旋风斩 猛力一击 勇猛冲锋 猛力蓄能 精准蓄能 锋锐蓄能 剑术专精 重型近战专精 斧类专精 锤类专精 长武器专精 战士坚韧 盾牌专精 重型盾牌专精 轻甲专精 重甲专精 反击预备 防御姿态 恐惧打击 破胆怒吼 惧怖连击 恐怖冲撞 恐惧之源 进攻姿态 撼地盾击 受身抵挡 浴血斗士 弓箭专精 火器专精 投掷专精 近战格挡 准备攻势 厚重攻势 等待攻势',
'法杖专精 法典专精 法杖挥击 奥法飞弹 奥法长枪 奥法刻纹 魔弹领域 奥法爆破 高等加速术 群体加速术 冰晶之地 寒冰箭 寒冰长枪 冰晶墙 冰晶护甲 冰晶剑 冻雨 暴风雪 烈焰之地 火球术 爆发火焰 烈焰斗篷 火焰剑 地幔岩浆 转运术 传送术 互换位置 镜影术 心智明晰 非凡感知',
'护符专精 法杖专精 治疗术 群体治疗术 快速治疗术 生命力涌现 复原术 圣光审判 圣光护佑 光亮术 烈阳圣光 光辉披风 闪光尘 光辉存在 黑暗缠绕 黑暗术 冰冷黑暗 黑暗意志 邪恶扭转 诡异治疗 暗影披风 黯蚀术 群体黯蚀术 恒久黯蚀 诅咒术 黑暗存在 锤类专精',
'火器专精 手枪专精 重火力专精 投掷专精 改装弹匣 弹匣速射 快速装弹 超载速装 快手速射 枪柄打击 屏息瞄准 瞄准 弱点狙击 破防狙击 狙击手隐匿 远程狙击 隐匿狙击 照明弹 闪光弹 烟雾弹 近身快射 突进射击']
R={k:{} for k in ('skills','items','statuses','units','formulas','texts')}
tags=set('debuff evil undead sacred'.split())
def expr(value):
    # Rank10 is a numeric step (0 or 1), so the data contains ordinary Expr trees.
    ops={ast.Add:'+',ast.Sub:'-',ast.Mult:'*',ast.Div:'/',ast.Gt:'>',ast.GtE:'>=',ast.Lt:'<',ast.LtE:'<=',ast.Eq:'==',ast.NotEq:'!=',ast.And:'&&',ast.Or:'||'}
    def tree(n):
        if isinstance(n,ast.Constant):
            return dict(t='str' if isinstance(n.value,str) else 'num',v=n.value)
        if isinstance(n,ast.Name):
            return expr('tier(SL,10)') if n.id=='T' else dict(t='var',name=n.id)
        if isinstance(n,ast.Call):return dict(t='call',fn=n.func.id,args=[tree(a) for a in n.args])
        if isinstance(n,ast.Attribute):return dict(t='field',obj=tree(n.value),name=n.attr)
        if isinstance(n,ast.UnaryOp):
            if isinstance(n.op,ast.Not):return dict(t='not',e=tree(n.operand))
            return dict(t='bin',op='-',l=expr(0),r=tree(n.operand))
        if isinstance(n,ast.IfExp):return dict(t='choose',condition=tree(n.test),yes=tree(n.body),no=tree(n.orelse))
        if isinstance(n,ast.BoolOp):return dict(t='bin',op=ops[type(n.op)],l=tree(n.values[0]),r=tree(n.values[1]))
        if isinstance(n,ast.Compare):return dict(t='bin',op=ops[type(n.ops[0])],l=tree(n.left),r=tree(n.comparators[0]))
        return dict(t='bin',op=ops[type(n.op)],l=tree(n.left),r=tree(n.right))
    return tree(ast.parse(str(value),mode='eval').body)
def op(operation,**fields):
    numeric='amount count duration strength accuracyScale damageScale delta distance radius chance extend levelLimit levelAdvantage value'.split()
    return {'op':operation,**{k:expr(v) if k in numeric or k=='if' else v for k,v in fields.items()}}
def stats(**pairs):return {k:expr(v) for k,v in pairs.items()}
def group(keys,v):return dict.fromkeys(keys.split(),v)
phys='SLASH_DEFENSE PIERCE_DEFENSE BLUNT_DEFENSE'
acc='MELEE_ACCURACY RANGED_ACCURACY MAGIC_ACCURACY'
ele='FIRE_DEFENSE ICE_DEFENSE LIGHTNING_DEFENSE'
def sid(k):return 'v04.status.'+k
def has(k,who='target'):return f"hasStatus({who},'{sid(k)}')"
def val(k,who='target'):return f"statusValue({who},'{sid(k)}','strength')"
def trigger(point,effects,condition='self.id == ctx.targetId'):
    return dict(id=point+'.'+str(len(effects)),point=point,condition=expr(condition),effects=effects)
def status(k,title,attributes=None,triggers=None,flags=None,negative=False):
    id=sid(k);R['texts']['status.'+id]=title
    R['statuses'][id]=dict(id=id,stacking='refresh',duration=3,values={'strength':dict(initial=0)},stats=stats(**(attributes or {})),
        flags=flags or [],tags=['debuff'] if negative else [],triggers=triggers or [])
    return id
def apply(k,v='SL',turns=3,who='targets',**kw):return op('applyStatus',target=who,statusId=sid(k),duration=turns,strength=v,**kw)
def remove(k,who='self'):return op('removeStatus',target=who,statusId=sid(k))
def change(k,delta,who='self',name='strength'):return op('modifyStatusValue',target=who,statusId=sid(k),name=name,delta=delta)
def dmg(v,element,who='target'):return op('damage',target=who,amount=v,damageType=element)
def push(n):return op('displace',target='target',distance=n,direction='away')
def move(n):return op('move',target='self',distance=n,direction='forward')
def gain(r,v,who='self'):return op('gainResource',target=who,resource=r,amount=v)
def save(kind,*effects,bonus=0,who='targets'):
    return op('save',target=who,kind=kind,debuffAccuracyFormula='v04.bucket',debuffAccuracyBase=expr(bonus),
        saveFormula='v04.bucket',saveBase=expr(0),onFail=list(effects))
def conditional(step,condition):return {**step,'if':expr(condition)}
def invoke(slot,tag=None,optional=False):
    if tag:tags.add(tag)
    return op('invokeItem',slot=slot,optional=optional,**({'tag':tag} if tag else {}))
def use_item(k,slot,tags_,damage=None,element='blunt',uses=None,steps=None,attributes=None,**fields):
    tags.update(tags_);id='v04.item.'+k
    item=dict(id=id,slot=slot,tags=tags_,useSteps=steps or [],**fields)
    if damage:item['weapon']=dict(damage=damage,damageType=element)
    if uses:item.update(consumable=True,battleUses=uses)
    if attributes:item['stats']=attributes
    R['items'][id]=item
def rank_stats(**m):return dict(stats=stats(**m))
def master(tag,kind):
    tags.add(tag)
    return dict(equipmentTag=tag,stats=stats(**{kind.upper()+'_ACCURACY':'SL'}),levels=[dict(tag=kind+'_attack',add=expr('SL*.25*T'))])
def on_cast(k,point='post:attack',who='self.id == ctx.sourceId'):return trigger(point,[remove(k)],who)
def dot(k,title,element,scale=1,decay=False):
    effects=[dmg(f'{scale}*strength',element,'self')]
    if decay:effects.extend([change(k,-1),conditional(remove(k),f"{val(k,'self')} <= 0")])
    status(k,title,triggers=[trigger('on:roundStart',effects)],negative=True)
def zone(k,power='SL',turns=3,radius=2.25,attributes=None,**opts):
    return op('zone',zoneId='v04.zone.'+k,strength=power,duration=turns,radius=radius,stats=stats(**(attributes or {})),**opts)
R['formulas']['v04.bucket']=expr('base*(1+panel+item+status)+flats')
R['formulas']['saveChance']=expr('max(.05,min(.95,.5+(save-accuracy)/100+adjust))')
status('marked','标记',negative=True);status('fear','恐惧',{'MELEE_ACCURACY':'-5*strength','MAGIC_ACCURACY':'-5*strength'},negative=True)
status('root','禁足',flags=['noMoving'],negative=True)
dot('burn','燃烧','fire',2,True);dot('frozen','冻结','cold');R['statuses'][sid('frozen')]['stats']=stats(FIRE_DEFENSE='-3*strength')
dot('erosion','黯蚀','shadow');dot('bleed','流血','pierce')
status('shield','临时生命',flags=['tempHp']);R['statuses'][sid('shield')]['values']['hp']=dict(initial=0,min=0)
status('dying','濒死',flags=['dying'])
for k,title,attr,value in [('power_charge','猛力蓄能','OUTGOING_DAMAGE_PCT','strength'),('precision_charge','精准蓄能','PRECISION_MOD','strength'),('keen_charge','锋锐蓄能','MELEE_CRIT_BONUS','strength/100'),('aim','瞄准','RANGED_ACCURACY','strength'),('steady_aim','屏息瞄准','RANGED_ACCURACY','strength')]:
    scope=" and hasTag(skill,'melee_attack')" if k=='keen_charge' else " and hasTag(skill,'ranged_attack')" if k in ('aim','steady_aim') else ''
    status(k,title,{attr:value},[on_cast(k,who='self.id == ctx.sourceId'+scope)])
status('magazine','改装弹匣',flags=['noCleanse'])
for name in ('capacity','penalty'):R['statuses'][sid('magazine')]['values'][name]=dict(initial=0,min=0)
status('overload','超载速装',triggers=[trigger('on:roundEnd',[change('magazine','strength',name='penalty'),change('magazine','-strength',name='capacity'),remove('overload')])])
status('empty','弹匣锁定')
status('greater_haste','高等迅捷',dict(MAIN_ACTION_COUNT='strength'));status('haste','迅捷',dict(SUB_ACTION_COUNT='strength'))
status('defensive','防御姿态',{**group(phys,'2*strength'),**group(ele,'2*strength*T'),**group(acc,'-2*strength')},[on_cast('defensive','post:move')])
status('offensive','进攻姿态',{**group(phys,'-2*strength'),**group(ele+' ARCANE_DEFENSE','-strength*T'),**group(acc,'2*strength'),
    'ATTACK_DAMAGE':'strength','EVADE':'-2*strength',**group('DEBUFF_MENTAL_ACCURACY DEBUFF_BODY_ACCURACY DEBUFF_MAGIC_ACCURACY','2*strength*T')},[on_cast('offensive','post:damage','self.id == ctx.targetId')])
status('riposte','反击预备',{**group(acc,'strength'),'ATTACK_DAMAGE':'strength*.5'},
    [trigger('post:attack',[change('riposte','SL')]),on_cast('riposte')])
status('bracing','受身抵挡',triggers=[trigger('pre:damage',[op('displace',target='self',direction='back',distance='1.5+3*T'),
    op('ctx.set',key='rawDamage',value='ctx.rawDamage*(.9-.1*T)')])])
status('bloodied','浴血斗士',{**group(acc,'2*strength'),'ATTACK_DAMAGE':'2*strength'},[trigger('pre:defeat',[gain('hp',1),remove('bloodied'),op('cancel')],'self.id == ctx.targetId and SL >= 10')])
status('armor_break','破防',group(phys,'-strength'),negative=True)
status('hide','狙击手隐匿',{'RANGED_ACCURACY':'2*strength'},[trigger('on:roundStart',[change('hide','5+5*T')]),on_cast('hide'),on_cast('hide','post:move'),on_cast('hide','post:damage','self.id == ctx.targetId')])
status('stealth','潜行');status('revealed','闪光尘',negative=True)
status('dazzled','目眩',{'PRECISION_MOD':-25},negative=True)
status('fortune','转运术',{'LUCK_ROLLS':'strength'})
status('mirror','镜影术',{'MIRRORS':'strength'})
status('ice_armor','冰晶护甲',{**group(phys+' FIRE_DEFENSE','2*strength'),'FIRE_RESIST_PCT':'-4*strength','FREEZE_IMMUNITY':'T'})
status('ice_sword','冰晶剑',{**group('SLASH_DAMAGE PIERCE_DAMAGE COLD_DAMAGE','2*strength'),**group('BLUNT_DAMAGE_MULTIPLIER FIRE_DAMAGE_MULTIPLIER LIGHTNING_DAMAGE_MULTIPLIER ARCANE_DAMAGE_MULTIPLIER SHADOW_DAMAGE_MULTIPLIER HOLY_DAMAGE_MULTIPLIER',-1)},[trigger('post:damage',[apply('frozen',1,3,'target')],"self.id == ctx.sourceId and SL >= 10 and hasTag(skill,'melee')")])
status('flame_cloak','烈焰斗篷',group(phys+' FIRE_DEFENSE','2*strength'),[trigger('on:roundStart',[apply('burn',1,3,'self',accumulate=True)]),
 trigger('post:damage',[dmg('strength','fire','source')],"self.id == ctx.targetId and hasTag(skill,'melee')")])
status('flame_sword','火焰剑',dict(FIRE_DAMAGE='2*strength'),[trigger('on:roundStart',[apply('burn',2,3,'self',accumulate=True)],'self.id == ctx.targetId and SL >= 10')])
status('life_surge','生命力涌现',triggers=[trigger('on:roundStart',[gain('hp','strength')])])
status('holy_ward','圣光护佑',group('EVADE SAVE_MAGIC SAVE_BODY SAVE_MENTAL','strength'))
status('radiant_cloak','光辉披风',dict(SAVE_MAGIC='2*strength',EVIL_EVADE='4*strength'),[trigger('on:roundStart',[gain('hp','5*T')])])
status('shadow_cloak','暗影披风',dict(SHADOW_DAMAGE='strength'))
status('clarity','心智明晰',dict(INT='2+strength'));status('perception','非凡感知',dict(PER='2+strength'))
for key,title,attr in [('ready_offense','准备攻势',group('MELEE_ACCURACY RANGED_ACCURACY','2*strength')),('heavy_offense','厚重攻势',group(phys,'2*strength')),('waiting_offense','等待攻势',{})]:
    status(key,title,attr)
for k,slot,t,damage,el in [
 ('sword','weapon','sword',14,'slash'),('axe','weapon','axe',16,'slash'),('maul','weapon','hammer heavy_melee',18,'blunt'),
 ('pike','weapon','polearm',15,'pierce'),('bow','weapon','bow',12,'pierce'),('rifle','weapon','firearm gun',16,'pierce'),
 ('pistol','weapon','pistol gun',12,'pierce'),('cannon','weapon','heavy_fire gun',24,'blunt'),('knife','weapon','throwing',10,'pierce'),
 ('staff','focus','staff',15,'arcane'),('codex','focus','codex',14,'arcane'),('amulet','focus','amulet',14,'holy'),
 ('shield','offhand','shield heavy_shield',8,'blunt'),('gloves','hands','glove',5,'blunt'),('boots','feet','boots',None,'blunt')]:
    use_item(k,slot,t.split(),damage,el)
use_item('armor','body',['heavy_armor'],attributes={'BLUNT_DEFENSE':2});use_item('leather','body',['light_armor'],attributes={'PIERCE_DEFENSE':1})
R['statuses'][sid('magazine')]['capacityLock']=sid('empty')
R['statuses'][sid('magazine')]['values']['strength']['min']=0
R['statuses'][sid('flame_cloak')]['strengthFrom']=dict(statusId=sid('burn'),minLevel=10)
R['statuses'][sid('fear')]['accuracyStat']='FEAR_ACCURACY'
R['statuses'][sid('hide')]['triggers']=[
    trigger('on:roundStart',[change('hide','5+5*T')]),
    trigger('pre:skill',[remove('hide')],"self.id == ctx.sourceId and (hasTag(skill,'attack') and not hasTag(skill,'from_stealth'))"),
    trigger('post:skill',[remove('hide')],"self.id == ctx.sourceId and hasTag(skill,'from_stealth')"),
    on_cast('hide','post:move'),trigger('post:damage',[remove('hide')],'self.id == ctx.targetId and ctx.final > 0')]
R['statuses'][sid('burn')]['forcedFailStat']='BURN_VULNERABLE'
R['statuses'][sid('flame_sword')]['strengthFrom']=dict(statusId=sid('burn'))
R['statuses'][sid('flame_sword')]['stats']=stats(FIRE_DAMAGE='2*(strength+linkedStrength)',MELEE_ACCURACY='linkedStrength')
R['statuses'][sid('fortune')]['advantageCharges']=True
R['statuses'][sid('mirror')]['decoy']=dict(chance=.75,min=.25,decay=.1)
R['statuses'][sid('mirror')]['values']['spent']=dict(initial=0,min=0)
R['statuses'][sid('frozen')]['blockedStat']='FREEZE_IMMUNITY'
for key in ('hide','stealth'):
    R['statuses'][sid(key)]['flags'].append('hidden')
    R['statuses'][sid(key)]['blockedStat']='REVEALED'
R['statuses'][sid('revealed')]['stats']['REVEALED']=expr(1)
R['statuses'][sid('bracing')]['triggers'][0]['effects'][1]['if']=expr('ctx.retreated > 0')
use_item('potion','pocket',['potion'],uses=4,steps=[gain('hp','15+SL')])
use_item('scroll','pocket',['scroll'],uses=3,steps=[op('revive',target='target',amount='target.maxHp*.25+SL')])
use_item('ward','pocket',['ward'],uses=4,steps=[apply('shield',0,3,'self'),change('shield','8+SL',name='hp')])
use_item('grenade','pocket',['grenade'],uses=6)
# Weapon use buckets last for one cast, including independent rolls in a repeat.
R['items']['v04.item.staff']['useTriggers']=[trigger('pre:calc.damage',[op('ctx.addFlat',value=1)],'self.id == ctx.sourceId')]
for gear,mode,chance,amount in [('shield','block',.3,.3),('boots','dodge',.05,0),('armor','guard',.2,.15)]:
    point='pre:attack' if mode=='dodge' else 'pre:damage'
    reaction=op('reactDefense',mode=mode,chance=chance,**({'amount':amount} if mode!='dodge' else {}))
    rule=trigger(point,[reaction],'self.id == ctx.targetId and self.reaction > 0')
    rule['window']='on:attack'
    R['items']['v04.item.'+gear]['triggers']=[rule]

def compile_skill(cls,key,row,d):
    id=f'v04.{cls}.{key}'; name=d['技能名称']
    active=d.get('主动效果',''); passive=d.get('技能被动效果','')
    spells=cls in ('mage','cleric')
    kind='magic' if spells else 'ranged' if cls=='marksman' or key=='ranged_attack' else 'melee'
    side={'自身':'self','盟友':'ally','敌人':'enemy','所有':'all','位置':'ground'}.get(d.get('目标类型'),'enemy' if cls=='marksman' else 'self')
    if key=='holy_ward':side='ally'
    if key in ('flare','flashbang','smoke','teleport','move'):side='ground'
    if key=='scroll':side='ally'
    pos=int(d.get('最大可选位置数',1));cap=int(d.get('最大可选目标数',1))
    cells=float(d.get('主动效果射程',8 if key=='scroll' else 1))
    if key=='move':cells=4
    shape='Circle' if side=='ground' or cap>1 else 'Melee' if side=='enemy' and kind=='melee' else 'Single'
    element='arcane' if cls=='mage' else 'holy' if cls=='cleric' else 'pierce' if kind=='ranged' else 'slash'
    cost=d.get('主动效果消耗','');mp=re.search(r'(\d*)SL点MP',cost)
    steps=[]; rule=None;rankRange=0;capBonus=0
    template='SelfAllyAura' if side in ('ally','self') or not active else 'MeleeSlash' if kind=='melee' else 'ProjectileBeamSky'
    variant='aura' if template=='SelfAllyAura' else 'slash' if kind=='melee' else 'bolt'
    segments=1; spec={}; skilltags={kind}
    if cls=='cleric':skilltags.add('shadow_school' if 16<=row<=27 else 'radiant_school')
    def attack(mult=1,precision=1,flat=None,el=None,auto=False,extra=0,bonus=0):
        nonlocal element
        if el:element=el
        attrs={'力量':'STR','敏捷':'AGI','感知':'PER','意志':'WIL','智力':'INT','体质':'CON'}
        def attribute(prefix,default):
            a=attrs.get(d.get(prefix+'主属性'),default);b=attrs.get(d.get(prefix+'副属性'),a)
            return f'({a}*2+{b})/3'
        dmgbase=flat if flat is not None else 'weaponDamage+SL+'+attribute('伤害','STR')
        damage=f'({dmgbase})+ATTACK_DAMAGE+typedDamage+({extra})'
        chance=f'HIT_CHANCE+({kind.upper()}_ACCURACY+{attribute("精准","AGI")}*.2+({bonus}))/100'
        return dict(op='attack',target='targets',damageType=el or element,attackKind=kind,useWeaponType=el is None,
            damageFormula='v04.bucket',damageBase=expr(damage),damageScale=expr(mult),accuracyScale=expr(f'({precision})*(1+PRECISION_MOD/100)'),
            precisionFormula='v04.bucket',precisionBase=expr(chance),evadeFormula='v04.bucket',evadeBase=expr(f'(EVADE+{kind.upper()}_EVADE)/100'),autoHit=auto)
    raw=d.get('调用物品','');slot={'武器':'weapon','法器':'focus','副手':'offhand','口袋':'pocket','脚部':'feet','手套':'hands'}.get(raw.split('，')[0])
    tag={'法杖':'staff','火器/手枪':'gun','手枪':'pistol','盾牌':'shield','卷轴':'scroll','药水':'potion','榴弹':'grenade'}.get(raw.split('，')[-1])
    if key=='pocket':tag='ward'
    if slot:steps.append(invoke(slot,tag,d.get('是否必须')=='否'))
    def buff(k,v='SL',turns=3,who='targets'):steps.append(apply(k,v,turns,who))
    def blast(k,**kw):
        nonlocal template,variant
        template='GroundZoneDecal';variant='rune';steps.append(zone(k,positions=pos,**kw))
    def dash(distance):
        nonlocal template,variant
        template='DashStrike';variant='afterimage';steps.append(move(distance))
    mastery={'sword':'melee','heavy_melee':'melee','axe':'melee','hammer':'melee','polearm':'melee','bow':'ranged',
        'firearm':'ranged','pistol':'ranged','heavy_fire':'ranged','throwing':'ranged','staff':'magic','codex':'magic','amulet':'magic'}
    base=key.removesuffix('_mastery')
    if key.endswith('_mastery') and base in mastery:rule=master(base,mastery[base])
    elif cls=='common':
        if key in ('melee_attack','ranged_attack','unarmed'):steps.append(attack(el='blunt' if key=='unarmed' else None))
        elif key=='move':dash(6)
        elif key.startswith('end_'):steps.append(op('endPhase',scope={'end_turn':'round','end_fast':'fast','end_slow':'slow'}[key]))
        elif key in ('vigilance','survey'):
            rule=rank_stats(INITIATIVE='SL',INITIATIVE_BONUS='SL')
            spec['initiative']=expr('2*PER+AGI' if key=='vigilance' else '2*AGI+INT');steps.append(op('declare'))
        elif key=='scroll':spec['dyingOnly']=True;variant='revive'
        elif key=='pocket':variant='shield'
        elif key=='potion':variant='heal'
    elif cls=='warrior':
        if key=='multi_attack':
            steps.append(op('repeat',count=2,steps=[attack('.65+.10*T')]));segments=2
        elif key=='whirlwind':steps.append(attack(.5));capBonus=2;variant='sweep'
        elif key=='mighty_blow':steps.append(attack('1.2+.05*T',.5));variant='impact'
        elif key=='charge':dash(6);steps.append(attack('1+.1*T',.75))
        elif key in ('power_charge','precision_charge','keen_charge'):
            variant='charge';buff(key,{'power_charge':'.5*SL','precision_charge':'SL','keen_charge':'1+T'}[key],1 if key=='keen_charge' else '1+T','self')
        elif key=='toughness':rule=rank_stats(**{**group(phys,'SL'),**group('SLASH_DEFENSE_PCT PIERCE_DEFENSE_PCT BLUNT_DEFENSE_PCT','5*T')})
        elif key in ('shield_mastery','heavy_shield_mastery'):
            heavy=key.startswith('heavy')
            rule=dict(equipmentTag='heavy_shield' if heavy else 'shield',**rank_stats(**{**group(phys,'SL'),**(group('FIRE_RESIST_PCT ICE_RESIST_PCT LIGHTNING_RESIST_PCT','5*T') if heavy else {})}))
            steps.extend([attack(1 if heavy else '1+.25*T',flat='2*SL',el='blunt'),save('body',push(1.5))])
        elif key in ('light_armor','heavy_armor'):
            tags.add(key);rule=dict(equipmentTag=key,**rank_stats(**{**group(phys,'SL'),**(dict(MOVE_METERS='1.5*T') if key=='light_armor' else group('BLUNT_RESIST_PCT PIERCE_RESIST_PCT SLASH_RESIST_PCT','5*T'))}))
        elif key=='riposte_guard':buff('riposte',0,'1+2*T')
        elif key in ('defensive_stance','offensive_stance'):buff(key.split('_')[0],turns=5)
        elif key=='fear_strike':steps.extend([attack(f'.9 if {has("fear")} else .75'),save('mental',apply('fear',1,'max(1,.2*SL*T)+FEAR_DURATION','target'))])
        elif key=='demoralize':shape='Cone';capBonus=2;steps.append(save('mental',apply('fear',1,'3+FEAR_DURATION','target')))
        elif key=='dread_combo':steps.extend([attack(),conditional(attack('.5+.25*T'),has('fear'))]);segments=2
        elif key=='terror_rush':dash(6);steps.extend([attack(.5),conditional(save('body',push(3),bonus='2*SL*T'),has('fear'))])
        elif key=='fear_source':rule=rank_stats(FEAR_ACCURACY='2*SL',FEAR_DURATION='.1*T*SL')
        elif key=='seismic_bash':dash(3);steps.append(save('body',push('1.5+1.5*T'),dmg('SL','blunt')))
        elif key=='roll_with_blow':buff('bracing')
        elif key=='bloodied_fighter':rule=dict(triggers=[trigger('post:damage',[apply('bloodied','SL',3,'self')],'self.id == ctx.targetId and (self.hp < self.maxHp*.25 and ctx.hpBefore >= self.maxHp*.25)')])
        elif key=='melee_parry':rule=rank_stats(MELEE_EVADE='(2+T)*SL')
        elif key.endswith('_offense'):
            rule=rank_stats(INITIATIVE='.5*SL',INITIATIVE_BONUS='.5*SL');spec['initiative']=expr({'ready_offense':'2*STR+AGI','heavy_offense':'2*AGI+CON','waiting_offense':'2*AGI+STR'}[key])
            steps.extend([op('declare'),apply(key,'SL',1,'self'),op('modifyOrder',target='self',delta=-1 if key=='ready_offense' else -2)])
            if key=='waiting_offense':steps.append(gain('secondary',1))
    elif cls=='mage':
        if key=='staff_strike':kind='melee';template='MeleeSlash';variant='impact';steps.extend([attack(flat='(3+T)*SL',el='blunt'),save('body',push(1.5))])
        elif key=='arcane_missiles':shape='Chain';variant='homing';segments=4;steps.append(attack(flat='(2+.5*T)*SL',el='arcane',auto=True))
        elif key=='arcane_lance':shape='Capsule';variant='beam';rankRange=2;steps.append(attack(1.1,.8))
        elif key=='arcane_inscription':blast(key,turns='3+2*T',attributes=dict(MAGIC_ACCURACY='strength',SPELL_MP_DISCOUNT='.5*strength'),anchor='caster',nonInteractive=True)
        elif key=='missile_domain':blast(key,power='SL*(1+.25*T)',castTag='magic',onCast=[dmg('strength','arcane','targets')],anchor='caster',nonInteractive=True)
        elif key=='arcane_blast':blast(key,turns=2,radius=1.5,emptyOnly=True,onExpire=[dmg('4*strength','arcane','targets'),save('magic',push(1.5),conditional(dmg('2*strength','arcane'),'SL >= 10'))])
        elif key in ('greater_haste','mass_haste'):
            buff('greater_haste' if key=='greater_haste' else 'haste','1+T' if key=='greater_haste' else 1);capBonus=2 if key=='mass_haste' else 0
        elif key=='frost_ground':element='cold';blast(key,turns='3+2*T',radius=2.25,attributes=dict(COLD_DAMAGE='strength',DEBUFF_MAGIC_ACCURACY='2*strength',FIRE_DEFENSE='-4*strength'),anchor='caster',element='cold',blockedBy='fire')
        elif key in ('ice_arrow','ice_lance'):
            n=1 if key=='ice_arrow' else 2
            steps.extend([attack(1 if n==1 else 1.2,1 if n==1 else .8,el='cold'),save('magic',apply('frozen',f'{n}*(1+T)',3,'target',accumulate=True))])
        elif key=='ice_wall':
            element='cold';blast(key,power='SL*(1+.5*T)',turns='3+2*T',radius=1.5,onTick=[dmg('strength','cold','targets'),save('body',apply('frozen',1,3,'target',accumulate=True))])
            steps[-1]['onEnter']=steps[-1]['onTick']
            steps[-1]['anchor']='summoned'
            steps.insert(len(steps)-1,op('summon',unitId='v04.unit.ice_wall',duration='3+2*T'));template='SummonSpawn';variant='wall'
        elif key in ('ice_armor','ice_sword'):element='cold';buff(key,turns='3+2*T');variant='shield' if key=='ice_armor' else 'aura'
        elif key=='freezing_rain':
            variant='sky';steps.extend([attack('.3+.1*T',el='cold'),save('magic',conditional(apply('root',1,3,'target'),val('frozen')+' >= 5'),apply('frozen','1+T',3,'target',accumulate=True))])
        elif key=='blizzard':variant='sky';steps.extend([attack(.5,el='cold',extra=val('frozen')+'*SL'),remove('frozen','targets'),conditional(save('magic',apply('root',1,1,'target')),'SL >= 10')])
        elif key=='flame_ground':element='fire';blast(key,radius='2.25+1.5*T',attributes=dict(FIRE_DAMAGE='2*strength',BURN_VULNERABLE=1),anchor='caster',element='fire',bonusFrom=dict(statusId=sid('burn'),stat='FIRE_DAMAGE'))
        elif key=='fireball':steps.extend([attack(.75,el='fire'),save('magic',apply('burn',3,3,'target',accumulate=True))]);capBonus=1;rankRange=2
        elif key=='flame_burst':steps.append(attack('1+.1*T',el='fire'));buff('burn','5+T',3,'self')
        elif key in ('flame_sword','flame_cloak'):element='fire';buff(key)
        elif key=='mantle_magma':variant='sky';steps.extend([attack(1.5,el='fire'),save('magic',apply('burn',5,3,'target',accumulate=True))]);rankRange=2;capBonus=1
        elif key=='fortune':buff(key,'1+T')
        elif key in ('teleport','swap'):rankRange=2;steps.append(op('teleport',target='target' if key=='swap' else 'self',swap=key=='swap'));template='DashStrike';variant='blink'
        elif key=='mirror_image':buff('mirror','floor(3+.1*SL)','3+2*T')
        elif key in ('clarity','perception'):buff(key,'.5*SL','3+2*T')
    elif cls=='cleric':
        if row>=16:element='shadow'
        if key in ('heal','mass_heal','quick_heal'):
            steps.append(gain('hp',{'heal':'target.maxHp*(.15+.005*SL)+2*SL*T','mass_heal':'target.maxHp*(.05+.0025*SL)+.5*SL*T','quick_heal':'target.maxHp*(.05+.02*T)+SL'}[key],'targets'));variant='heal'
        elif key=='life_surge':buff(key,'SL*(1+.5*T)')
        elif key=='restore':steps.append(op('statusEdit',target='targets',tag='debuff',levelLimit='SL',highest=True,chance='.25+.005*SL',levelAdvantage='.01*T'))
        elif key=='holy_judgment':steps.append(attack("1 if hasTag(target,'evil') or hasTag(target,'undead') else .8",el='holy',extra='SL*T'));variant='sky'
        elif key=='holy_ward':buff(key,turns='3+2*T');variant='shield'
        elif key in ('light','sunlight','darkness','cold_darkness'):
            bright=key in ('light','sunlight')
            atts=group(acc if key!='light' else 'MELEE_ACCURACY RANGED_ACCURACY','strength' if bright else '-2*strength')
            if key=='cold_darkness':atts={'PRECISION_MOD':-25}
            ticks=[dmg('strength','cold','targets'),conditional(dmg('strength','shadow','targets'),"hasTag(target,'sacred')")] if key=='cold_darkness' else [conditional(dmg('strength','fire','targets'),"hasTag(target,'undead') or hasTag(target,'evil')")] if key=='sunlight' else []
            blast(key,power='SL*(1+.5*T)' if key in ('cold_darkness','sunlight') else 'SL',radius='2.25+3*T' if key in ('light','darkness') else 2.25,attributes=atts,onTick=ticks,side='enemy' if key=='darkness' else 'all')
        elif key=='radiant_cloak':buff(key)
        elif key=='glitterdust':steps.append(save('magic',remove('hide','target'),remove('stealth','target'),apply('revealed',1,'3+2*T','target')));skilltags.add('reveal')
        elif key in ('radiant_presence','dark_presence'):
            school='radiant_school' if key=='radiant_presence' else 'shadow_school'
            rule=dict(stance=school,levels=[dict(tag=school,add=expr('.5*SL+5*T')),dict(tag='shadow_school' if school=='radiant_school' else 'radiant_school',factor=expr(.25))])
        elif key=='dark_bind':steps.extend([attack(.75,el='shadow',extra="SL*T if hasTag(target,'sacred') else 0"),apply('marked',1)])
        elif key=='dark_will':rule=dict(woundedAllies=dict(threshold=expr('.05*T'),stats=stats(**group('MAGIC_ACCURACY DEBUFF_MAGIC_ACCURACY SHADOW_DAMAGE','SL'))))
        elif key=='evil_twist':rankRange=4;steps.append(save('magic',op('statusEdit',target='target',transfer=True,levelLimit='SL',otherwise=[dmg('2*SL','shadow')])))
        elif key=='uncanny_heal':steps.extend([op('randomHeal',target='targets',amount='target.maxHp*(.5+.25*T)'),save('body',apply('bleed', 'SL*(.5+.5*T)',3,'target'))])
        elif key=='shadow_cloak':buff(key);buff('stealth',1,'1+2*T')
        elif key in ('erosion','mass_erosion'):
            mass=key=='mass_erosion';steps.extend([attack('.25+.15*T' if mass else '.5+.25*T',el='shadow'),save('magic',apply('erosion','.5*SL' if mass else 'SL',3,'target'))])
        elif key=='lasting_erosion':steps.append(save('magic',apply('erosion','2*SL',5,'target'),bonus=f'2*SL*T if {has("erosion")} else 0'))
        elif key=='curse':steps.append(save('magic',op('statusEdit',target='target',tag='debuff',extend=f'2+3*T if {has("erosion")} else 2',otherwise=[apply('erosion','SL',3,'target')])))
    elif cls=='marksman':
        mag=val('magazine','self')
        if key=='magazine':rule=dict(chargeStatus=sid(key),capacity=expr('floor(4+.1*SL*T)'))
        elif key in ('magazine_shot','quick_draw'):
            spec['requires']=expr(mag+' >= 1');steps.append(change('magazine',-1));variant='bullet'
            if key=='magazine_shot':steps.append(attack('.75+.05*T'))
            else:
                shape='Chain';steps.append(attack(f'1 if target.id == ctx.targetId else .5+.1*T', '1 if target.id == ctx.targetId else .5'));steps.append(change('magazine',-100));buff('empty',1,1,'self');spec['secondaryCost']=1
        elif key in ('quick_reload','overload_reload'):
            steps.append(change('magazine','min(4,2+.1*SL*T)' if key=='quick_reload' else '4+T'));variant='charge'
            if key=='overload_reload':buff('overload','2+T',2)
        elif key=='gun_bash':kind='melee';template='MeleeSlash';variant='impact';steps.extend([attack(flat='3*SL',el='blunt'),save('body',push('1.5+1.5*T'))])
        elif key in ('steady_aim','aim'):buff(key,'(4+T)*SL' if key=='steady_aim' else '(2+T)*SL',1,'self');buff('marked',1)
        elif key in ('weakpoint_shot','hidden_shot','advancing_shot'):
            if key=='advancing_shot':dash(3)
            mult={'weakpoint_shot':f'1.25 if {has("marked")} else .8','hidden_shot':f'1 if {has("marked")} else .75','advancing_shot':f'(.9 if {has("marked")} else .75)+.05*T'}[key]
            hit=attack(mult,bonus='SL*T' if key=='weakpoint_shot' else 0)
            if key=='hidden_shot':spec['requires']=expr(has('hide','self'));hit['critScale']=expr('.05*T');hit['critFactor']=expr(f'1+T if {has("marked")} else 1')
            steps.extend([hit,remove('marked','targets')])
        elif key=='armor_piercer':steps.extend([attack(.5),save('body',apply('armor_break',f'(2+T)*SL+(SL if {has("marked")} else 0)',3,'target')),remove('marked','targets')])
        elif key=='sniper_hide':buff('hide')
        elif key=='long_shot':rankRange=4;steps.append(attack(.75))
        elif key=='flare':
            skilltags.add('reveal');steps.extend([conditional(save('body',remove('hide','target'),remove('stealth','target'),apply('marked',1,3,'target')),has('hide')+' or '+has('stealth')),conditional(zone('light',turns=1,attributes=group(acc,'strength')),'SL >= 10')]);variant='arc'
        elif key=='flashbang':capBonus=2;steps.append(save('body',apply('dazzled','SL',1,'target')));variant='arc'
        elif key=='smoke':blast(key,power='SL*(1+.5*T)',attributes=dict(PRECISION_MOD='-.5*strength',EVADE='strength'),blockedBy='wind')
        elif key=='close_shot':steps.append(attack('.5+.05*T',1.2))
    if not active and not rule:raise ValueError(name+' has no passive')
    if active and (not steps or all(s['op']=='invokeItem' for s in steps) and key not in ('pocket','potion','scroll')):raise ValueError(name+' has no steps')
    def has_attack(instructions):
        return any(s['op']=='attack' or s['op']=='repeat' and has_attack(s['steps']) for s in instructions)
    if has_attack(steps):skilltags.update([kind+'_attack','attack'])
    if key=='hidden_shot':skilltags.add('from_stealth')
    if key in ('freezing_rain','fireball'):
        for step in steps:
            if step['op']=='save':step['independent']=True
    if key in ('light','sunlight','darkness','cold_darkness','flare'):
        for z in (i for i in steps if i['op']=='zone'):
            z['element']=z['zoneId'].split('.')[-1]
            if key in ('light','flare'):z['excludeTags']=['undead','evil'];z['blockedBy']='cold_darkness'
            if key=='sunlight':
                z['side']='ally';z['excludeTags']=['evil','undead']
                z['auras']=[dict(includeTags=['evil','undead'],stats=stats(**group(acc,'-2*strength')))]
            if key=='darkness':z['blockedBy']='sunlight'
            if z.get('onTick'):z['onEnter']=z['onTick']
    if key in ('fear_strike','demoralize','fireball','mantle_magma'):
        for check in (i for i in steps if i['op']=='save'):check['againstStatus']=sid('fear' if key in ('fear_strike','demoralize') else 'burn')
    if key=='quick_draw':
        spec['targetCapacity']=expr('1+'+mag)
        for hit in steps:
            if hit['op']=='attack':hit['independent']=True
    if key in ('whirlwind','frost_ground','flame_ground','arcane_inscription','missile_domain'):spec['casterCentered']=True
    if key=='mantle_magma':spec['randomSelection']=True
    if side in ('self','ally','enemy'):spec['targetSide']=side
    if side=='self' and key not in ('move',):shape='Single'
    if shape=='Circle':spec['radius']=max(1.5,1.5*(pos**.5))
    if shape=='Cone':spec['angleDegrees']=105
    if shape=='Capsule':spec.update(width=1.5,length=cells*1.5)
    if shape=='Chain':spec.update(bounceRange=4.5,bounces=cap-1)
    if rule:spec['passiveRule']=rule
    if mp:spec['mpPerLevel']=int(mp.group(1) or 1)
    if rankRange:spec['rangeBonus']=expr(str(rankRange*1.5)+'*T')
    if key in ('potion','pocket','scroll'):element='holy'
    tags.update(skilltags)
    skill=dict(id=id,skill_code=id,textKey=id,source={'sheet':labels[classes.index(cls)]+'技能表','row':row,**d},
        enabled=bool(active),tags=sorted(skilltags),range=cells*1.5,shape=shape,trajectory='Parabolic' if variant in ('sky','arc') else 'Linear',
        actionKind='secondary' if '次要' in cost and '主要' not in cost else 'primary',
        actionCost=1 if ('动作' in cost or key=='seismic_bash') else 0,mpCost=0,maxTargets=expr(f'{cap}+{capBonus}*T'),
        presentationId=id,recipe=dict(template=template,element=element,variant=variant,segments=segments),steps=steps,**spec)
    R['skills'][id]=skill;R['texts'][id]=name;R['texts'][id+'.description']='\n'.join(filter(None,[passive,active]))
for cls,label,ids,titles in zip(classes,labels,codes,expected):
    rows=sheets[label+'技能表']; entries=dict(zip(titles.split(),ids.split(),strict=True))
    if set(entries)!={d['技能名称'] for _,d in rows} or len(rows)!=len(entries):raise ValueError(label+' skill identities changed')
    for row,d in rows:compile_skill(cls,entries[d['技能名称']],row,d)
baseline=json.loads((project/'Assets/StreamingAssets/chapter1_release.json').read_text('utf-8-sig'))['units']['hero.protagonist']['stats']
common=['v04.common.'+k for k in codes[0].split()]
for idx in range(1,5):
    cls=classes[idx];id='v04.class.'+cls;panel=dict(baseline,MAX_HP=250,MAX_MP=300,INITIATIVE=35,INT=14,PER=12,WIL=14,CON=12)
    extra='MELEE_ACCURACY MAGIC_ACCURACY RANGED_ACCURACY ATTACK_DAMAGE EVADE MELEE_EVADE RANGED_EVADE MAGIC_EVADE PRECISION_MOD FEAR_DURATION'
    extra+=' '+' '.join(k.upper()+'_DAMAGE' for k in ['fire','cold','lightning','arcane','shadow','holy','slash','blunt','pierce'])
    panel.update(dict.fromkeys(extra.split(),0))
    loadout={'warrior':'sword shield armor','mage':'staff','cleric':'amulet maul','marksman':'rifle pistol'}[cls].split()
    if cls=='mage':loadout+=['sword']
    eq=[dict(itemId='v04.item.'+k,**({'count':6} if k in ('potion','ward','scroll','grenade') else {})) for k in loadout+['gloves','boots','potion','ward','scroll','grenade']]
    R['units'][id]=dict(id=id,collisionRadius=.4,stats=panel,skills=['v04.'+cls+'.'+k for k in codes[idx].split()]+common,presets=[],equipment=eq)
    R['texts'][id]=labels[idx]
wall='v04.unit.ice_wall';tags.add('obstacle');R['units'][wall]=dict(id=wall,collisionRadius=.75,stats=dict(baseline,MAX_HP=40,MAIN_ACTION_COUNT=0,SUB_ACTION_COUNT=0,MOVE_METERS=0),skills=[],tags=['obstacle'],presets=[])
R['texts'][wall]='冰晶墙';R['tags']=sorted(tags)
for item,name in zip(R['items'],'长剑 战斧 战锤 长矛 长弓 火枪 手枪 重炮 飞刀 法杖 法典 护符 重盾 手套 靴子 重甲 轻甲 治疗药水 复苏卷轴 护盾符石 榴弹'.split(),strict=True):
    R['texts'][item]=name
for skill in R['skills'].values():
    for instruction in skill['steps']:
        if instruction['op']=='zone':R['texts'].setdefault(instruction['zoneId'],R['texts'][skill['id']])

R['practiceUnits']=[dict(id='fallen_ally',unitId='ally.spirit_warden',factionId='Player',controlMode='AIPreset',position=[-1,.08,2.8],initialDamage=999,startingStatuses=[sid('dying')]),
    dict(id='target_cluster',unitId='practice.target',factionId='Corrupted',controlMode='AIPreset',position=[1.6,.08,.7])]
# One entity per line keeps diffs local without duplicating the workbook in separate manifests.
parts=[]
for table in ('statuses','skills','items'):
    for entry in R[table].values():
        for owner in (entry,entry.get('passiveRule',{})):
            for i,t in enumerate(owner.get('triggers',[])):t['id']=t['point']+'.'+str(i)
for k,v in R.items():
    if isinstance(v,dict):
        parts.append(json.dumps(k)+': {\n'+',\n'.join('  '+json.dumps(id,ensure_ascii=False)+': '+json.dumps(row,ensure_ascii=False,separators=(',',':')) for id,row in v.items())+'\n}')
    else:parts.append(json.dumps(k)+': '+json.dumps(v,ensure_ascii=False))
output.parent.mkdir(parents=True,exist_ok=True)
output.write_text('{\n'+',\n'.join(parts)+'\n}\n',encoding='utf-8')
print(f'{len(R["skills"])} skills, {len(R["items"])} items, {len(R["statuses"])} statuses -> {output}')

