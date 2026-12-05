"""Compile the six named T2 sheets using the existing expression and instruction schema."""
from copy import deepcopy
import re
from v04_dsl import R, tags, expr, op, stats, group, phys, acc, sid, status, apply, invoke, use_item

LABELS = dict(shaman='萨满', astrologer='占星师', blademaster='剑圣', guardian='守护骑士',
              necromancer='黑魔法师', berserker='狂战士')
DODGE = 'MELEE_EVADE RANGED_EVADE MAGIC_EVADE'
SAVES = 'SAVE_BODY SAVE_MAGIC SAVE_MENTAL SAVE_ENVIRONMENT'
ELEMENTS = dict(fire='火', cold='冰', lightning='雷', slash='风', blunt='土')
Q = 'tier(SL,20)'

def summon(unit, level, count=1, duration=None, bonuses=None, **fields):
    result = op('summon', unitId='v04.unit.'+unit, atCaster=fields.pop('atCaster',True), usePresets=True, count=count, **fields)
    result['level'] = expr(level)
    if duration is not None: result['duration'] = expr(duration)
    if bonuses: result['stats'] = stats(**bonuses)
    return result

def sacrifice(tag, count=1, order='oldest', **opts):
    return op('sacrifice', tag=tag, count=count, order=order, **opts)

def hit(scale=1, element='slash', kind='melee', accuracy=1, base=None, **opts):
    key = kind.upper()
    item = dict(op='attack',target='targets',attackKind=kind,damageType=element,
                damageFormula='v04.bucket',precisionFormula='v04.bucket',evadeFormula='v04.bucket',
                damageBase=expr(base or 'weaponDamage+SL+ATTACK_DAMAGE+typedDamage'),
                precisionBase=expr(f'HIT_CHANCE+{key}_ACCURACY/100'),
                evadeBase=expr(f'(EVADE+{key}_EVADE)/100'),damageScale=expr(scale),accuracyScale=expr(accuracy))
    return dict(item, **opts)

class Sheet:
    def __init__(self, cls, rows):
        self.cls = cls
        self.rows = {row['技能名称']:(n,row) for n,row in rows}
        self.skills = []
        if len(self.rows)!=len(rows): raise ValueError('Duplicate skill name in '+cls)

    def add(self, name, code, steps=(), *, side='enemy', kind=None, element=None, template=None,
            slot=None, area=False, capBonus=0, rangeBonus=0, tags_=(), rule=None, requires=None,
            cells=None, variant=None, segments=1, **extra):
        row,d = self.rows.pop(name)
        active = d.get('主动效果','')
        passive = d.get('技能被动效果','')
        magic = self.cls in ('astrologer','shaman','necromancer','druid','benediction') or self.cls in ('bard','assassin','onimusha','spellknight') and kind=='magic'
        kind = kind or ('magic' if magic else 'melee')
        mapped = {'自身':'self','位置':'ground','己方召唤物':'ally','盟友':'ally','敌人':'enemy','所有':'all'}
        side = mapped.get(d.get('目标类型'),side)
        cost = d.get('主动效果消耗','')
        reaction = active.startswith('触发') or '反应' in cost
        fields = dict(extra)
        shape = 'Circle' if area or side=='ground' or int(d.get('最大可选目标数',1))>1 or capBonus else 'Single'
        if fields.pop('atSelf',False): side,shape = 'self','Single'
        if side=='self':shape='Single'
        if side!='ground': fields['targetSide']=side
        cap = int(d.get('最大可选目标数',4 if area else 1))
        if shape=='Circle': fields['radius']=float(fields.pop('areaRadius',1.5*max(1,int(d.get('最大可选位置数',4 if area else 1)))**.5))
        cells=float(d.get('主动效果射程',cells if cells is not None else 1 if side=='self' else 8 if magic or side=='ally' else 2))
        element = element or ('arcane' if magic else 'slash')
        template = template or ('SelfAllyAura' if side in ('self','ally') or not active else 'ProjectileBeamSky' if magic else 'MeleeSlash')
        skilltags = {kind,*tags_}
        if any(s.get('op')=='attack' for s in steps): skilltags.update(('attack',kind+'_attack'))
        item = d.get('调用物品')
        slot = {'法器':'focus','武器':'weapon','盾牌':'offhand'}.get(item,slot)
        steps = list(steps)
        attributes={'力量':'STR','敏捷':'AGI','感知':'PER','意志':'WIL','智力':'INT','体质':'CON','魅力':'CHA'}
        def weighted(stem,default):
            main=attributes.get(d.get(stem+'主属性'),default)
            secondary=attributes.get(d.get(stem+'副属性'),main)
            return f'(2*{main}+{secondary})/3'
        for step in steps:
            if step.get('op')!='attack':continue
            if step['damageBase']==expr('weaponDamage+SL+ATTACK_DAMAGE+typedDamage'):
                step['damageBase']=expr('weaponDamage+SL+ATTACK_DAMAGE+typedDamage+'+weighted('伤害','INT' if magic else 'STR'))
            attack_kind=step['attackKind'] if self.cls in ('bard','assassin','druid','onimusha','benediction','spellknight') else kind
            step['precisionBase']=expr(f"HIT_CHANCE+({attack_kind.upper()}_ACCURACY+.2*{weighted('精准','INT' if magic else 'AGI')})/100")
        if slot and active and not any(s.get('op')=='invokeItem' for s in steps):
            steps.insert(0,invoke(slot,'shield' if item=='盾牌' else None, d.get('是否必须')=='否'))
        id='v04.'+self.cls+'.'+code
        if id in R['skills']: raise ValueError(id)
        if rule: fields['passiveRule']=rule
        if requires: fields['requires']=expr(requires)
        if rangeBonus: fields['rangeBonus']=expr(rangeBonus)
        mp=re.search(r'(\d*)SL点MP',cost)
        mpRate=int(mp.group(1) or 1) if mp else (4 if magic and active and not cost else 0)
        if mpRate:fields['mpPerLevel']=mpRate
        if not active and not rule or active and not steps: raise ValueError('Missing behaviour '+id)
        if reaction: fields['actionKind']='reaction'
        tags.update(skilltags)
        R['skills'][id]=dict(id=id,skill_code=id,textKey=id,source=dict(sheet=LABELS[self.cls],row=row,**d),
            enabled=bool(active),tags=sorted(skilltags),range=cells*1.5,shape=shape,trajectory='Parabolic' if variant=='sky' else 'Linear',
            actionKind='secondary' if '次要' in cost else 'primary',actionCost=int(bool(active)),mpCost=0,
            maxTargets=expr(f'{cap}+({capBonus})'),presentationId=id,
            recipe=dict(template=template,element=element,variant=variant or template,segments=segments),steps=steps)
        R['skills'][id].update(fields)
        R['texts'][id]=name
        R['texts'][id+'.description']='\n'.join(filter(None,(passive,active)))
        self.skills.append(id)
        return id

    def copy(self,name,old,tag=None):
        source=R['skills'][old]
        row,d=self.rows.pop(name)
        code=old.split('.')[-1]
        id='v04.'+self.cls+'.'+code
        skill=deepcopy(source)
        skill.update(id=id,skill_code=id,presentationId=id,textKey=id,source=dict(sheet=LABELS[self.cls],row=row,**d))
        if tag: tags.add(tag);skill['tags']=sorted(set(skill['tags'])|{tag})
        R['skills'][id]=skill
        R['texts'][id]=name
        R['texts'][id+'.description']='\n'.join(filter(None,(d.get('技能被动效果'),d.get('主动效果'))))
        self.skills.append(id)

def add_m3(sheets,baseline,common):
    from v04_m3_casters import shaman, astrologer, necromancer, caster_statuses
    from v04_m3_martial import blademaster, guardian, berserker, martial_statuses
    caster_statuses();martial_statuses()
    for name,chip in [('dueling_blade','剑圣副剑'),('greatblade','重型长剑')]:
        use_item(name,'offhand' if name=='dueling_blade' else 'weapon',
                 ['sword','side_weapon'] if name=='dueling_blade' else ['sword','heavy_melee','two_handed'],12 if name=='dueling_blade' else 18,'slash')
        R['texts']['v04.item.'+name]=chip
    gear=dict(shaman='staff leather',astrologer='staff leather',necromancer='codex leather',
              guardian='sword shield armor',blademaster='sword dueling_blade leather',berserker='greatblade leather')
    use_item('saber','weapon',['saber'],13,'slash')
    R['texts']['v04.item.saber']='单刀'
    for cls,fn in [('shaman',shaman),('astrologer',astrologer),('blademaster',blademaster),('guardian',guardian),('necromancer',necromancer),('berserker',berserker)]:
        sheet=Sheet(cls,sheets[LABELS[cls]])
        fn(sheet)
        if sheet.rows: raise ValueError(f'Unmapped {cls} rows: {list(sheet.rows)}')
        id='v04.class.'+cls
        unit=deepcopy(R['units']['v04.class.warrior'])
        unit.update(id=id,skills=sorted(sheet.skills,key=lambda s:R['skills'][s]['source']['row'])+common,
                    equipment=[dict(itemId='v04.item.'+k) for k in gear[cls].split()]+[e for e in unit['equipment'] if e['itemId'].split('.')[-1] in ('gloves','boots','potion','scroll','ward','grenade')])
        unit['stats'].update(MAX_MP=500,CHA=10,LEVEL=20)
        if cls in ('necromancer','astrologer','shaman'):unit['tags']=['magic']
        R['units'][id]=unit;R['texts'][id]=LABELS[cls]
    templates={f'totem_{e}':(label+'元素图腾',['totem'],e) for e,label in ELEMENTS.items()}
    templates.update(colossus=('图腾巨像',['colossus'],'blunt'),stone_wall=('岩石墙',['obstacle'],'blunt'))
    for k,n,t in [('corpse','死尸','corpse'),('skeleton','骷髅','skeleton'),('dead_hand','亡者之手','hand'),
                  ('fresh_corpse','新鲜死尸','corpse'),('bloated_corpse','肿胀死尸','corpse'),
                  ('bone_swordsman','骷髅剑士','skeleton'),('bone_archer','骷髅弓箭手','skeleton'),
                  ('death_knight','死亡骑士','corpse'),('bone_serpent','骸骨巨蛇','skeleton'),
                  ('tomb_guard','君陵禁卫','elite_undead'),('bone_dragon','骸骨飞龙','elite_undead')]:
        templates[k]=(n,['undead',t],'pierce' if k=='bone_archer' else 'shadow')
    for key,(label,unit_tags,element) in templates.items():
        id='v04.unit.'+key
        inert='totem' in unit_tags or 'obstacle' in unit_tags
        stats_=dict(baseline,MAX_HP=40 if inert else 65,MAX_MP=20,INITIATIVE=10,MAIN_ACTION_COUNT=0 if inert or key=='colossus' else 1,SUB_ACTION_COUNT=0,MOVE_METERS=0 if inert else 6)
        ranged=key=='bone_archer'
        skill='v04.common.'+('ranged_attack' if ranged else 'melee_attack')
        R['units'][id]=dict(id=id,stats=stats_,collisionRadius=.35,tags=unit_tags,element=element,
            skills=[] if inert else [skill],presets=[] if inert else [dict(skillId=skill,gates=[],approach=True)],
            equipment=[] if inert else [dict(itemId='v04.item.'+('bow' if ranged else 'sword'))])
        tags.update(unit_tags);R['texts'][id]=label
    R['tags']=sorted(tags)

