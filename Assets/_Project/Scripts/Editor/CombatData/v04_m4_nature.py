from compile_v04_m4 import *

def druid(s):
    base,high,full='nature_avatar','greater_avatar','perfect_avatar'
    domain='v04.zone.nature_domain'
    nature='v04.druid.'+base
    def territory(count=1,**opts):
        return op('growZone',zoneId=domain,skillId=nature,count=count,**opts)
    def pulse(steps,side):
        return op('zonePulse',zoneId=domain,side=side,steps=steps)
    tiers=[(base,'自然化身',10,dict(MAX_MP='SL*strength',MAX_HP='.5*SL*strength',HP_REGEN='5*strength')),
        (high,'高等自然化身',10,dict(MAX_HP_PCT='strength',SUB_ACTION_COUNT='1+tier(strength,3)',MAIN_ACTION_COUNT='tier(strength,5)')),
        (full,'完满自然化身',5,dict(OUTGOING_DAMAGE_PCT='5*strength',HEAL_GIVEN_PCT='5*strength',**group(ele,'SL*strength')))]
    for index,(key,name,cap,attrs) in enumerate(tiers):
        st=state(key,name,attrs,flags=['noCleanse'],appearance=['nature','grove','elder'][index],duration=None)
        st['values']['strength'].update(initial=1,max=cap,min=1)
        if index:st['requiresStrength']=dict(statusId=sid(tiers[index-1][0]),minimum=5)
        rule=dict(initialStatus=sid(key))
        if not index:
            rule['triggers']=[trigger('on:roundStart',[territory(1,seed=True)],SELF+' and round==1')]
        s.add(name,key,rule=rule)
    # The first matching trait wins. The ordinary environment and the higher forms share these variants.
    variants=[]
    for traits,attrs,advanced,hostile,damage in [
        (['forest','grass','wood','DryWheat'],group(DODGE,'strength'),group(acc,'strength'),group(acc+' '+DODGE,'-2*strength'),'slash'),
        (['desert','dry','scrub'],group(SAVES,'strength'),group(DEBUFF_ACC,'strength'),group(SAVES+' '+DEBUFF_ACC,'-2*strength'),'fire'),
        (['shallow','deep','wet','Water','ElectrifiedWater'],dict(MP_TICK='.5*strength'),dict(HP_REGEN='.5*strength'),dict(HP_REGEN='-strength'),'cold'),
        (['rock','mountain','hill'],dict(HP_REGEN='.5*strength'),dict(MP_TICK='.5*strength'),dict(MP_TICK='-strength'),'blunt'),
        ([],dict(MAX_HP='strength'),dict(MAX_MP='strength'),group('MAX_HP MAX_MP','-2*strength'),None)]:
        variants.append(dict(traits=traits,stats=stats(**attrs),auras=[
            dict(ownerForm=sid(high),stats=stats(**advanced)),dict(ownerForm=sid(full),side='enemy',stats=stats(**hostile))],damageType=damage))
    R['skills'][nature]['territory']=dict(zoneId=domain,variants=variants,blockedElements=['evil','darkness','curse'],protectionStatus=sid('nature_purification'))
    def act(name,key,tier,steps,*,growth=1,**opts):
        if tier!=base:opts['formStatus']=sid(tier)
        if growth:steps=list(steps)+[change(tier,growth)]
        s.add(name,key,steps,**opts)
    act('自然生长','natural_growth',base,[territory(1,steps=[save('body',push(1.5))],limit=expr('1+2*Q'))],side='ground',template='GroundZoneDecal')
    types='SLASH PIERCE BLUNT FIRE ICE LIGHTNING HOLY SHADOW ARCANE WATER'.split()
    state('photosynthesis','光合休眠',dict(OUTGOING_DAMAGE_PCT=-100,**{k+'_DEFENSE_PCT':-50 for k in types}),flags=['noActing'],
          onExit=[gain('hp','self.maxHp*.01*SL+(2*SL*Q if inLight else 0)'),gain('mp','self.maxMp*.005*SL+(4*SL*Q if inLight else 0)')])
    act('光合休眠','photosynthesis',base,[selfbuff('photosynthesis','SL',1)],side='self')
    act('狂野生长','wild_growth',base,[territory('2+Q'),op('modifyInitiative',target='self',delta=-5)],growth='1+.05*SL',side='ground',template='GroundZoneDecal')
    act('自然之进军','nature_march',base,[territory('1+.05*SL+Q',steps=[save('body',dmg('SL','blunt'))])],side='ground',template='GroundZoneDecal')
    shield=state('nature_shield','自然护盾',flags=['tempHp'],shieldEfficiency=dict(shadow=.5))
    shield['values']['hp']=dict(initial=0,min=0)
    act('生养疗息','nurturing_rest',base,[pulse([gain('hp','2*SL','targets'),gain('mp','SL','targets')]+[conditional(i,'SL>=20') for i in ward('nature_shield','2*SL',3)],'ally')],side='self')
    act('自然束缚','nature_bind',base,[dict(save('magic',apply('root',1,'1+Q','target')),disadvantage=expr('inOwnedZone'))])
    act('荆棘缠身','thorn_snare',high,[hit(.75,'pierce','magic'),save('magic',apply('bleed','.5*SL',3,'target'),apply('root',1,1,'target'))],slot='focus',rangeBonus='3*Q',element='pierce')
    act('根须猛击','root_slam',high,[hit(.8,'blunt','magic'),save('body',push(6))],rangeBonus='3*Q',element='blunt')
    state('vitality_burst','生命力爆发',dict(HP_REGEN='2*strength'),triggers=[trigger('on:roundStart',[conditional(op('statusEdit',target='self',tag='debuff',lowest=True,levelLimit='SL-1',chance=.5),'SL>=20')])])
    act('生命力爆发','vitality_burst',high,[apply('vitality_burst','1.5*SL if inOwnedZone else SL',3)],side='ally')
    outcomes=[conditional(dict(dmg('(4+2*Q)*SL',k),unmitigated=True),f"zoneDamageType=='{k}'") for k in ('slash','fire','cold','blunt')]
    outcomes.append(conditional(op('loseResource',target='target',resource='mp',amount='(4+2*Q)*SL'),"zoneDamageType==''"))
    act('自然之怒','natures_wrath',high,[pulse([save('body',*outcomes)],'enemy')],side='self',template='GroundZoneDecal')
    def treant(army=False):
        return summon('treant','SL+ownedZoneLevel',atCaster=False,bonuses=dict(MAX_HP='6.5*Q',OUTGOING_DAMAGE_PCT='10*Q' if army else '0'))
    act('召唤自然存在','summon_treant',high,[treant()],side='ground',template='SummonSpawn')
    act('自然狂潮','wild_tide',high,[territory('min(5+Q,1+.1*SL)',both=True)],side='ground',template='GroundZoneDecal')
    state('nature_purification','自然净化')
    act('自然净化','nature_purification',high,[selfbuff('nature_purification')],side='self')
    state('avatar_growth','完满化身成长',triggers=[trigger('on:roundEnd',[change(full,1)])])
    eden=state('eden_shield','伊甸之果实',flags=['tempHp'],duration=None,shieldEfficiency=dict(shadow=.5),manaOnAbsorb=1,damageFromMana=.05,
               triggers=[trigger('on:roundStart',[op('restoreShield',target='self',statusId=sid('eden_shield'),amount='4*SL')])])
    eden['values'].update(hp=dict(initial=0,min=0),maximum=dict(initial=0))
    for name,key,steps,template in [
        ('自然之使徒','nature_apostles',[op('zonePulse',zoneId=domain,side='zone',steps=[treant(True)])],'SummonSpawn'),
        ('生命之呼唤','call_of_life',[pulse([gain('hp','target.maxHp','targets'),gain('mp','target.maxMp','targets')]+ward('nature_shield','(4+2*Q)*SL','5+5*Q'),'ally')],'SelfAllyAura'),
        ('伊甸之果实','fruit_of_eden',[op('lifeShield',target='self',statusId=sid('eden_shield'),duration='10 if SL>=20 else 0',amount='2*max(0,self.hp-1)',extra=expr('2*SL*Q'))],'SelfAllyAura')]:
        state(key+'_chosen',name+'已选',flags=['noCleanse'],duration=None)
        others=[other for other in ('nature_apostles','call_of_life','fruit_of_eden') if key!=other]
        act(name,key,full,steps+[selfbuff('avatar_growth',1,5),permanent(key+'_chosen',1)],side='self',template=template,growth=0,requires=' and '.join('not '+has(k+'_chosen','self') for k in others))
    for name,key,st in [('群体非凡感知','mass_perception','perception'),('群体坚定话语','mass_steadfast_words','steadfast_words'),('群体犀牛之力','mass_rhino_strength','rhino_strength'),('群体豪猪之体','mass_porcupine_vigor','porcupine_vigor'),('群体豹猫之敏','mass_ocelot_agility','ocelot_agility')]:
        attribute={'perception':'PER','steadfast_words':'WIL','rhino_strength':'STR','porcupine_vigor':'CON','ocelot_agility':'AGI'}[st]
        state(key,name,{attribute:'2+strength'})
        s.add(name,key,[apply(key,'.2*SL',3)],side='ally',area=True,capBonus='Q')
    unit=deepcopy(R['units']['v04.unit.bone_swordsman'])
    unit.update(id='v04.unit.treant',tags=['plant'],element='blunt',equipment=[dict(itemId='v04.item.maul')])
    R['units'][unit['id']]=unit;R['texts'][unit['id']]='树人';tags.add('plant')
