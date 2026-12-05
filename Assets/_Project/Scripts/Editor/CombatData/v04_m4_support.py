from compile_v04_m4 import *

def benediction(s):
    def add(name,key,steps,**opts):
        s.add(name,key,steps,side=opts.pop('side','ally'),element='holy',**opts)
    for name,key,pct,extra,mass in [('高等治疗术','greater_heal','.2+.005*SL',3,False),('群体高等治疗术','mass_greater_heal','.1+.0025*SL',1,True)]:
        add(name,key,[gain('hp',f'target.maxHp*({pct})+{extra}*SL*Q','targets')],area=mass,tags_=['healing'])
    state('abundant_life','充沛生命力',dict(HP_REGEN='strength',MP_TICK='.5*strength',SAVE_BODY='2*strength'))
    add('充沛生命力','abundant_life',[apply('abundant_life','SL','3+2*Q')],area=True,tags_=['healing'])
    add('回春之风','reviving_wind',[op('revive',target='target',amount='max(1,.01*target.maxHp) if SL>=20 else 1')],dyingOnly=True,tags_=['healing'])
    add('高等复原术','greater_restore',[op('statusEdit',target='targets',tag='debuff',highest=True,levelLimit='SL-1',chance=.9,certainGap=expr('5 if SL>=20 else 1000'))])
    add('群体复原术','mass_restore',[op('statusEdit',target='targets',tag='debuff',highest=True,levelLimit='actorLevel',chance='.25+.005*SL',levelAdvantage='.01*T',referenceLevel=expr('actorLevel'))],area=True)
    for key,name,tag in [('evil_ward','反邪恶结界','evil'),('undead_ward','反亡灵结界','undead')]:
        st=state(key,name,flags=['tempHp'],triggers=[
            trigger('pre:calc.evade',[op('ctx.addFlat',value='.02*strength')],SELF+f" and hasTag(source,'{tag}')"),
            trigger('pre:save',[op('ctx.set',key='adjust',value='ctx.adjust+.02*strength')],SELF+f" and hasTag(source,'{tag}')")])
        st['values']['hp']=dict(initial=0,min=0)
        add(name,key,ward(key,'2*SL','3+2*Q'))
    for name,key,attrs in [
        ('强健祝福','stout_blessing',{**group('STR CON','2+.1*SL'),**group('MELEE_ACCURACY MELEE_EVADE SAVE_BODY','strength')}),
        ('迅猛祝福','swift_blessing',{**group('AGI','2+.1*SL'),**group('MELEE_EVADE RANGED_ACCURACY RANGED_EVADE','strength'),'INITIATIVE':'2*strength'}),
        ('明智祝福','wise_blessing',{**group('INT PER','2+.1*SL'),**group('RANGED_ACCURACY MAGIC_ACCURACY MAGIC_EVADE SAVE_MAGIC','strength')}),
        ('武装祝福','arms_blessing',{}),('抵抗祝福','resist_blessing',group(SAVES,'4*strength'))]:
        st=state(key,name,attrs)
        if key=='arms_blessing':
            tags.update(('mastery','expert'));st['levels']=[dict(anyTags=['mastery','expert','martial_mastery'],minLearned=2,add=expr('.2*strength'))]
        add(name,key,[apply(key,'SL','3+2*Q+BLESS_DURATION')],tags_=['blessing'])
    for name,key,stat,boost,tag in [('疗愈研究家','healing_studies','HEAL_OTHER','2*SL','healing'),('祝福研究家','blessing_studies','BLESS_DURATION','1+.05*SL','blessing')]:
        add(name,key,[],rule=dict(stats=stats(**{stat:boost}),levels=[dict(tag=tag,minLearned=2,add=expr('.1*SL*Q'))]))
    reveal=save('magic',op('removeStatus',target='target',tag='concealment'),who='targets')
    for name,key,turns,attrs,ticks in [
        ('闪光结界','flash_ward','3+2*Q',{**group('MELEE_ACCURACY MAGIC_ACCURACY','-strength'),'RANGED_ACCURACY':'-2*strength','SEE_HIDDEN':1,'REVEALED':1},[]),
        ('恒久光辉','endless_light','20',group(acc+' '+DODGE,'-strength'),[]),
        ('灼热光辉','searing_light','3+2*Q',group(acc,'-strength'),[dmg('strength','fire','targets'),dmg('strength','holy','targets'),conditional(dmg('strength','holy','targets'),"hasTag(target,'evil') or hasTag(target,'undead')")]),
        ('荆棘光辉','thorn_light','3+2*Q',{},[save('environment',apply('root',1,1,'target'),apply('bleed','.5*strength',3,'target'))]),
        ('利剑光辉','sword_light','3+2*Q',{},[save('environment',dmg('4*strength','slash'),apply('bleed','.5*strength',3,'target'))])]:
        z=zone(key,'SL',turns,3,attrs,element='light',onTick=ticks)
        if key=='flash_ward':
            z['enterOnCreate']=True
            z['onEnter']=[conditional(reveal,"hasFlag(target,'hidden')")]
        if key=='endless_light':z['permanentAt']=20
        add(name,key,[z],side='ground',template='GroundZoneDecal',area=True)
    add('高等圣光审判','greater_judgment',[hit("1.2 if hasTag(target,'evil') or hasTag(target,'undead') else 1",'holy','magic')],slot='focus',side='enemy',rangeBonus='3*Q')
    state('greater_brand','高等正义烙印',dict(HOLY_DEFENSE_PCT=-75,HOLY_RESIST_FLAT='-strength'),negative=True)
    add('高等正义烙印','greater_brand',[save('magic',apply('greater_brand','SL','3+2*Q','target'))],side='enemy')

def bard(s):
    def mastery(name,key,attrs,equipment=None):
        st=state(key,name,attrs,flags=['noCleanse'])
        st['values']['levelValue']=dict(initial=1,min=0)
        s.add(name,key,rule=dict(initialStatus=sid(key),levelStatus=sid(key),initialStrength=expr('SL'),**(dict(equipmentTag=equipment) if equipment else {})))
        if equipment:st['statEquipment']=equipment
    music='music_theory';dance='sword_dance';speech='rhetoric'
    mastery('乐理精通',music,dict(MP_TICK='.5*strength',MAX_MP='2*strength'),'instrument')
    mastery('剑舞精通',dance,group('MELEE_ACCURACY MELEE_EVADE RANGED_EVADE','strength'))
    mastery('修辞精通',speech,group('SAVE_MENTAL DEBUFF_MENTAL_ACCURACY','4*strength'))
    def act(name,key,school,steps,*,cost=.25,threshold=0,**opts):
        if threshold:opts['requires']=f"skillLevelOf(self,'v04.bard.{school}') >= {threshold}*actorLevel"
        steps=list(steps)+[op('adjustPractice',target='self',statusId=sid(school),delta=f'{cost}*SL',**({'lockZero':True} if cost==0 else {}))]
        s.add(name,key,steps,kind=opts.pop('kind','magic' if school!=dance else 'melee'),element=opts.pop('element','holy' if school==music else 'slash' if school==dance else 'shadow'),**opts)
    for name,key,attrs in [('振奋组曲','rousing_suite',group(acc+' '+DEBUFF_ACC,'strength')),
        ('勇气组曲','courage_suite',group(DODGE+' '+SAVES,'strength')),
        ('坚定组曲','steadfast_suite',{**group('SAVE_BODY SAVE_ENVIRONMENT','strength'),**group('SLASH_RESIST_FLAT PIERCE_RESIST_FLAT BLUNT_RESIST_FLAT','.5*strength')}),
        ('希望组曲','hope_suite',{**group(acc,'strength'),'HP_REGEN':'.5*strength'})]:
        state(key,name,attrs,appearance='aura')
        act(name,key,music,([gain('hp','5*SL','targets')] if key=='hope_suite' else [])+[apply(key,'SL','3+2*Q')],area=True,side='ally',slot='focus')
    state('symphony','激昂交响曲',dict(MAIN_ACTION_COUNT='1+.05*strength',INITIATIVE='strength'),appearance='aura')
    state('nocturne','沉眠小夜曲',{**group(DODGE+' SAVE_MAGIC SAVE_MENTAL','-strength'),'MP_TICK_PCT':-90},negative=True)
    for name,key,step,side in [('激昂交响曲','symphony',apply('symphony','SL',5),'ally'),
        ('静心协奏曲','serene_concerto',op('statusEdit',target='targets',tag='debuff',highest=True,chance=.9,overLevelPenalty=expr(.05)),'ally'),
        ('沉眠小夜曲','nocturne',save('mental',apply('nocturne','SL',3,'target')),'enemy')]:
        act(name,key,music,[step],cost=.2,threshold=1,area=True,side=side,rangeBonus='6*Q',capBonus='Q',slot='focus',element='lightning' if key=='symphony' else ('shadow' if key=='nocturne' else 'holy'))
    state('andante','如歌的行板',{**group('STR CON AGI PER INT WIL CHA','1+.1*strength'),**group('MAX_HP MAX_MP','4*strength'),**group('HP_REGEN MP_TICK','strength'),'INITIATIVE':'2*strength'},appearance='aura')
    act('如歌的行板','andante',music,[apply('andante')],threshold=2,cost=0,area=True,side='ally',capBonus='2*Q',slot='focus')
    state('dancers_grace','舞者眷顾',group(DODGE,'strength'))
    grace=apply('dancers_grace')
    act('前行剑舞','advancing_dance',dance,[dict(move('6+3*Q'),alongAllies=[apply('dancers_grace','SL',3,'target')]),hit(.25)],slot='weapon',template='DashStrike',cells=6,aimedMove=True)
    act('换位剑舞','exchange_dance',dance,[op('teleport',target='target',swap=True),grace],side='ally',rangeBonus='6*Q',template='DashStrike')
    for name,key,direction,mass in [('屏退剑舞','retreat_dance','back',False),('冲锋剑舞','charge_dance','forward',True)]:
        act(name,key,dance,([] if mass else [move(3)])+[op('assistMove',target='targets',direction=direction,distance='6+3*Q'),grace],side='ally',area=mass,template='DashStrike')
    state('distraction','扰乱剑舞',negative=True,actionFailure=expr('.005*strength'))
    act('扰乱剑舞','disrupting_dance',dance,[hit(.25),save('mental',apply('distraction','SL',1,'target'))],slot='weapon',rangeBonus='6*Q')
    act('复起剑舞','revival_dance',dance,[op('revive',target='target',amount=1,chance='min(.95,.25+.15*Q+.05*max(0,target.CON-5))')],side='ally',dyingOnly=True)
    kinds='SLASH PIERCE BLUNT FIRE ICE LIGHTNING HOLY SHADOW'.split()
    state('ruin_dance','毁灭之业舞',{**{e+'_RESIST_FLAT':'-4*strength' for e in kinds},**{e+'_TAKEN_PCT':20 for e in kinds}},negative=True)
    act('毁灭之业舞','ruin_dance',dance,[dict(save('mental',apply('ruin_dance','SL',3,'target')),onPass=[dmg('8*SL','fire')])],threshold=2,cost=0,area=True,capBonus='2*Q',element='fire',template='GroundZoneDecal')
    state('vicious_curse','恶毒诅咒',group(acc+' '+DODGE+' '+DEBUFF_ACC+' '+SAVES,'-strength'),negative=True)
    act('恶毒诅咒','vicious_curse',speech,[save('mental',apply('marked',1,3,'target'),apply('vicious_curse','SL','2+3*Q','target'))])
    state('frailty','易伤预言',{**group(phys,'-2*strength'),**group(ele,'-strength')},negative=True)
    mark=conditional(apply('marked',1,3,'target'),'SL>=20')
    act('易伤预言','frailty_prophecy',speech,[save('mental',apply('frailty','SL',3,'target'),mark)])
    state('rebuke','威严叱骂',rollMode='disadvantage',negative=True)
    state('advice','清醒建议',rollMode='advantage')
    act('威严叱骂','stern_rebuke',speech,[save('mental',apply('rebuke','2+.05*SL',3,'target'),mark)])
    act('清醒建议','clear_advice',speech,[apply('advice','2+.05*SL','3+2*Q')],side='ally')
    retry=dict(triggers=[trigger(point,[op('triggerSkill',skillId='v04.bard.timely_assertion',recipient='target')],
        'target.factionId==self.factionId and ctx.passed==0') for point in ('on:save','on:accuracyCheck')])
    act('及时断言','timely_assertion',speech,[op('retryCheck',target='target',amount='SL')],rangeBonus='3*Q',side='ally',rule=retry)
    state('doom_prophecy','末日之预言',triggers=[trigger('on:roundStart',[dict(dmg('4*strength*'+val('marked','self'),'fire','self'),unmitigated=True)])],negative=True)
    act('末日之预言','doom_prophecy',speech,[dict(save('mental',apply('doom_prophecy','SL',3,'target')),onPass=[apply('marked',1,3,'target')])],cost=0,threshold=2,area=True,capBonus='2*Q')
    inherit(s,'轻甲行家','v04.blademaster.light_armor_expert')
    for n,k in [('近战','melee'),('远程','ranged'),('魔法','magic')]:dodge_expert(s,n+'闪避行家',k)
