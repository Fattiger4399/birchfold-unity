"""Compile the final six workbook sheets. Row names, including inherited rows, are checked."""
from copy import deepcopy
from compile_v04_m3 import LABELS, Sheet, hit, summon, DODGE, SAVES
from v04_dsl import *

CLASSES = dict(bard='吟游诗人', assassin='刺客', druid='德鲁伊', onimusha='鬼武者',
               benediction='疗愈祝福师', spellknight='魔能骑士')
DEBUFF_ACC = 'DEBUFF_BODY_ACCURACY DEBUFF_MAGIC_ACCURACY DEBUFF_MENTAL_ACCURACY DEBUFF_ENVIRONMENT_ACCURACY'
SELF='self.id == ctx.targetId'
SOURCE='self.id == ctx.sourceId'
INCOMING=SELF+' and self.factionId != source.factionId'
def state(key,title,attributes=None,*,triggers=None,flags=None,negative=False,**fields):
    if sid(key) in R['statuses']:raise ValueError('Duplicate status '+key)
    status(key,title,attributes,triggers,flags,negative)
    d=R['statuses'][sid(key)]
    d.update(fields)
    return d

def permanent(key,amount='SL',who='self'):
    return op('applyStatus',target=who,statusId=sid(key),strength=amount)

def selfbuff(key,amount='SL',turns='3+2*Q'):
    return apply(key,amount,turns,'self')

def ward(key,amount,turns,who='targets'):
    return [remove(key,who),apply(key,'SL',turns,who),change(key,amount,who,'hp')]

def reaction(s,key,point,condition,recipient='target'):
    return dict(triggers=[trigger(point,[op('triggerSkill',skillId=f'v04.{s.cls}.{key}',recipient=recipient)],condition)])

def inherit(s,name,old):
    # Copy instructions only when both effect cells match. Costs/ranges may differ across sheets.
    src=R['skills'][old]
    row,d=s.rows[name]
    for k in ('主动效果','技能被动效果'):
        if d.get(k,'')!=src['source'].get(k,''): raise ValueError(f'{name}: changed {k}')
    s.copy(name,old)
    new=R['skills'][s.skills[-1]]
    def retarget(node):
        if isinstance(node,list):
            for x in node:retarget(x)
        if isinstance(node,dict):
            for k,v in node.items():
                if v==old:node[k]=new['id']
                else:retarget(v)
    for field in ['passiveRule','steps']:retarget(new.get(field))
    if new['enabled'] and not d.get('主动效果消耗'):
        new['actionCost']=1
        new.pop('mpPerLevel',None)
        if 'magic' in new['tags']:new['mpPerLevel']=4
    if new['enabled'] and not d.get('主动效果射程'):
        new['range']=1.5*(1 if new.get('targetSide')=='self' else 8 if new.get('targetSide')=='ally' or 'magic' in new['tags'] else 2)
    return new

def dodge_expert(s,name,kind):
    s.add(name,kind+'_evasion',rule=rank_stats(**{kind.upper()+'_EVADE':'(3+2*Q)*SL'}))

def add_m4(sheets,common):
    from v04_m4_support import bard,benediction
    from v04_m4_martial import assassin,onimusha,spellknight
    from v04_m4_nature import druid
    LABELS.update(CLASSES)
    use_item('lute','focus',['instrument'],10,'arcane')
    R['texts']['v04.item.lute']='行旅鲁特琴'
    gear=dict(bard='sword lute leather',assassin='dagger pistol amulet leather',druid='staff leather',
              onimusha='saber amulet leather',benediction='amulet maul leather',spellknight='greatblade amulet armor')
    for group,(cls,fn) in enumerate(zip(CLASSES,[bard,assassin,druid,onimusha,benediction,spellknight],strict=True)):
        sheet=Sheet(cls,sheets[CLASSES[cls]])
        fn(sheet)
        if sheet.rows or len(sheet.skills)!=[28,26,24,23,22,22][group]:raise ValueError((cls,sheet.rows))
        unit=deepcopy(R['units']['v04.class.warrior'])
        id='v04.class.'+cls
        unit.update(id=id,skills=sorted(sheet.skills,key=lambda k:R['skills'][k]['source']['row'])+common,
                    equipment=[dict(itemId='v04.item.'+k) for k in gear[cls].split()]+
                    [e for e in unit['equipment'] if e['itemId'].split('.')[-1] in ('gloves','boots','potion','scroll','ward','grenade')])
        unit['stats'].update(MAX_MP=500,CHA=10,LEVEL=20,BLESS_DURATION=0)
        R['units'][id]=unit;R['texts'][id]=CLASSES[cls]
    # Blessings also apply to qualified skills from earlier milestones without changing those definitions.
    martial=[key for key in R['skills'] if R['texts'][key].endswith(('行家','专精'))]
    R['statuses'][sid('arms_blessing')]['levels']=[dict(skillIds=martial,minLearned=2,add=expr('.2*strength'))]
    R['gymGroups']={'v04.class.'+cls:3 for cls in CLASSES}
    R['tags']=sorted(tags)
