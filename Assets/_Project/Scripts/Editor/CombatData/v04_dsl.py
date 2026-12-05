import ast
import re
import zipfile
import xml.etree.ElementTree as E

def read_sheets(path):
    with zipfile.ZipFile(path) as z:
        root=lambda file:E.fromstring(z.read(file))
        strings=[''.join(si.itertext()) for si in root('xl/sharedStrings.xml')] if 'xl/sharedStrings.xml' in z.namelist() else []
        rel={r.get('Id'):r.get('Target') for r in root('xl/_rels/workbook.xml.rels')}
        for sheet in root('xl/workbook.xml').findall('.//{*}sheet'):
            rid=sheet.get('{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id')
            headers={}
            rows=[]
            part=rel[rid].lstrip('/') if rel[rid].startswith('/') else 'xl/'+rel[rid]
            for row in root(part).findall('.//{*}sheetData/{*}row'):
                cells={}
                for c in row.findall('{*}c'):
                    v=c.findtext('{*}v')
                    if c.get('t')=='inlineStr':
                        v=''.join(t.text or '' for t in c.findall('.//{*}t'))
                    elif c.get('t')=='s' and v is not None:
                        v=strings[int(v)]
                    if v is not None and v.strip():
                        cells[re.match('[A-Z]+',c.get('r')).group()]=v.strip()
                if row.get('r')=='1': headers=cells
                elif cells: rows.append((int(row.get('r')), {headers[k]:v for k,v in cells.items() if k in headers}))
            yield sheet.get('name'),rows


R={k:{} for k in ('skills','items','statuses','units','formulas','texts')}
tags=set('debuff evil undead sacred'.split())
def expr(value):
    # Rank10 is a numeric step (0 or 1), so the data contains ordinary Expr trees.
    ops={ast.Add:'+',ast.Sub:'-',ast.Mult:'*',ast.Div:'/',ast.Gt:'>',ast.GtE:'>=',ast.Lt:'<',ast.LtE:'<=',ast.Eq:'==',ast.NotEq:'!=',ast.And:'&&',ast.Or:'||'}
    def tree(n):
        if isinstance(n,ast.Constant):
            return dict(t='str' if isinstance(n.value,str) else 'num',v=n.value)
        if isinstance(n,ast.Name):
            return expr('tier(SL,20)') if n.id=='Q' else expr('tier(SL,10)') if n.id=='T' else dict(t='var',name=n.id)
        if isinstance(n,ast.Call):return dict(t='call',fn=n.func.id,args=[tree(a) for a in n.args])
        if isinstance(n,ast.Attribute):return dict(t='field',obj=tree(n.value),name=n.attr)
        if isinstance(n,ast.UnaryOp):
            if isinstance(n.op,ast.Not):return dict(t='not',e=tree(n.operand))
            return dict(t='bin',op='-',l=expr(0),r=tree(n.operand))
        if isinstance(n,ast.IfExp):return dict(t='choose',condition=tree(n.test),yes=tree(n.body),no=tree(n.orelse))
        if isinstance(n,ast.BoolOp):
            result=tree(n.values[0])
            for v in n.values[1:]:result=dict(t='bin',op=ops[type(n.op)],l=result,r=tree(v))
            return result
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
