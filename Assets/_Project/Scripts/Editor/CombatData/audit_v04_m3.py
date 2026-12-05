"""Rebuild the M3 review from the compiled roster and observed test results, run from project root."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parents[5]
DATA=ROOT/'Assets/_Project/CombatData'
REPORT=DATA/'reports'
BASE='32b4b8b'
ROSTER=DATA/'V04Roster/Resources/V04Roster/Roster.json'
CLASSES={'shaman':('萨满',30),'astrologer':('占星师',27),'blademaster':('剑圣',27),
         'guardian':('守护骑士',25),'necromancer':('黑魔法师',24),'berserker':('狂战士',23)}
SHEET=Path(r'C:\woe\设计表\V0.4\职业设计表.xlsx')

def git(*args):
    return subprocess.check_output(['git','-c','core.safecrlf=false','-C',str(ROOT),*args])
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
def cases(path):
    return {t.get('fullname'):t.get('result') for t in ET.parse(path).iter('test-case')}
def cell(value):
    return str(value).replace('|','／').replace('\n','<br>')
def main(offline, menu_log):
    data=json.loads(ROSTER.read_text('utf8'))
    old=json.loads(git('show',BASE+':'+ROSTER.relative_to(ROOT).as_posix()))
    for table in ('skills','units','items','texts','formulas','statuses'):
        assert all(data[table].get(key)==val for key,val in old[table].items()),table
    assert len(set(data['skills']))==len({s['skill_code'] for s in data['skills'].values()})==378
    original=cases(REPORT/'M2_V04_EditMode.xml');assert len(original)==399
    xml=REPORT/'M3_V04_EditMode.xml'
    result=cases(xml) if xml.exists() else cases(offline) if offline else {}
    known=sum(result.get(key)=='Passed' for key in original)
    tally=Counter(result.values())
    lines=['# M3 六个 T2 职业逐技审计','',
        f'基线 `{BASE}`。V0.4 已编译 378 / 523 技（72.3%），本次新增 156 技。三维距离统一为 1 格 = 1.5 m。',
        f'\n工作簿 SHA-256 为 `{digest(SHEET)}`。编译器按首行列名读取，按中文名匹配英文标识，源行号和原字段保存在每个技能的 `source`。',
        '\nM1/M2 的 222 个技能及原有单位、物品、状态、公式和本地化条目已经与基线 JSON 逐值比对。',
        '\n## 测试与实机验收','']
    lines.append(f'{"Unity EditMode" if xml.exists() else "独立 Mono / NUnit（BattleCore 子集）"} 共通过 {tally["Passed"]}、失败 {tally["Failed"]}、跳过 {tally["Skipped"]}。原 399 项按用例全名匹配，本次取得 {known} 项通过记录。')
    skills=[s for s in data['skills'].values() if s['id'].split('.')[1] in CLASSES]
    direct=sum(s['enabled'] and s['actionKind']!='reaction' for s in skills)
    react=sum(s['enabled'] and s['actionKind']=='reaction' for s in skills)
    pure=sum(not s['enabled'] for s in skills)
    templates=Counter(s['recipe']['template'] for s in skills)
    colors=Counter(s['recipe']['element'] for s in skills)
    lines.append(f'\n三档逐技用例涉及主动 {direct} 技、反应 {react} 技、纯被动 {pure} 技，共 {3*len(skills)} 组技能与等级组合。逐技列记录施放或装备条件下激活的结果。下列专项断言另行校验条件、数值和副作用。')
    lines.append('\n表现数据含 '+str(len(templates))+' 个模板、'+str(len(colors))+' 系配色。本期新增 '+str(len(set(data['units'])-set(old['units']))-len(CLASSES))+' 个召唤模板。'+ '、'.join(f'{k} × {v}' for k,v in templates.items())+'。')
    screenshot=ROOT/'VerificationRenders/BattleGym/04_BattleGym_V04_M3.png'
    if xml.exists():
        run=ET.parse(xml).getroot()
        lines.extend(['',f'正式 XML 为 `{xml.name}`。原有 {known}/{len(original)} 项通过，M3 新增 {sum(key not in original and value=="Passed" for key,value in result.items())} 项通过。{run.get("start-time")} 至 {run.get("end-time")}。'])
    if menu_log:
        log=menu_log.read_text('utf8',errors='replace')
        assert 'BattleGym build and repeat validation passed' in log
        scene=DATA/'Scenes/BattleGym.unity'
        lines.extend(['',f'Unity 6000.0.84f1 通过 VerifyMenu 连续执行两次 Build Standalone BattleGym Scene。重复执行前后逐字节一致，包含非活动对象在内的 Missing Script 数为 0。场景 SHA-256 为 `{digest(scene)}`。'])
    if not xml.exists():
        lines.append('\nUnity 全量 EditMode XML 尚缺。Unity 首轮批处理在编译阶段退出并遗留 Temp/UnityLockfile。修正后已用 Unity 自带 Roslyn 编译两个运行时程序集及两个 EditMode 测试程序集。场景菜单双跑、Missing Script 扫描和 Play Mode 回归仍待 Unity 执行。')
    if offline and not xml.exists():
        lines.append(f'\n筛选方法为运行全部不需要 Unity 本机 API 的 BattleCore 测试，单列实测 XML `{offline.name}`。未执行的 Unity 场景、表现测试和调用 Unity 原生日志的 240 场回放均不计入该数字。')
    if screenshot.exists() and xml.exists():
        from PIL import Image
        import math
        with Image.open(screenshot) as im:
            im.load()
            w,h=im.size
            rgb=im.convert('RGB')
            histogram=rgb.convert('L').histogram()
            lit=sum(histogram[1:])
            colors=rgb.getcolors(maxcolors=w*h)
            entropy=-sum(n/(w*h)*math.log2(n/(w*h)) for n in histogram if n)
            assert (w,h)==(1600,900) and lit>w*h/10 and len(colors)>40
        gym=next(value for name,value in result.items() if name.endswith('.SixT2ClassesPresentAndReturnControl'))
        lines.extend(['',f'六职业 Play Mode 用例结果为 {gym}。截图 `{screenshot.relative_to(ROOT).as_posix()}`，{w} × {h}，{screenshot.stat().st_size} 字节，{len(colors)} 种 RGB 颜色，灰度熵 {entropy:.3f} bit。截图 SHA-256 为 `{digest(screenshot)}`。'])
    if not screenshot.exists():lines.append('\n实机截图尚缺。实机测试代码按 1600 × 900 合成战场相机与实时 UI Toolkit，并校验像素和 HUD 覆盖。')
    lines.extend(['','## 原表缺省与演武规则','',
        '- 表中明确写出的 124 条 20 级、26 条 10 级条款采用各自阈值。另有 6 行未给出固定等级质变。',
        '- 缺少消耗时，主动使用 1 主要动作，明示触发的使用 1 反应动作。法术缺省 4 × SL MP，武技缺省 0 MP。纯被动不消费资源。表内明确写出动作但未给 MP 时按 0 MP。',
        '- 缺少距离时，自身 1 格、法术或援护 8 格、常规近战 2 格。明示冲锋或方向移动依移动条款。无指定目标数时单体 1，范围 4；群体位置换算为米制圆形足迹，路径突击使用胶囊。',
        '- 依原文决定主手、副手、盾和法器调用。献祭、无需道具的状态与移动只执行其自身步骤。继承的 T1 同名技能沿用原校验通过的指令。',
        '- 演武为每职业配备可用装备并附带通用技能。未规定基础数值的召唤模板采用独立演武面板。死骑和骨蛇的缺省持续时间为 3 轮。风与土分别沿用挥砍和钝击伤害通道。直接对自己施法的召唤放置在施法者坐标，模型重叠时仅错开外观。',
        '- 低等级亡者之手按整组校验。SL 1 需要 3.3 等级容量，同级亡灵之主仅有 2。合法施放用例提升独立被动，另有用例检查同级失败时 MP、行动和召唤数量。演武场允许在拥有反应资源时试演反应技能，战斗钩子亦能真实触发。',
        '- 星图加速和缓慢在原表恢复行动数之外按需求联动顺位、先攻和移动。它们精确驱散对应的相反状态。只有在门禁取得相应测试记录时，该列才标为通过。',
        '', '## 专项断言',''])
    for name in ('RandomChainRetainsFirstTargetAndPreviewIsRepeatable','DungeonCarriesOnlyPersistentHeroCounters','DeathLordRejectsOverBudgetBatchBeforeAnyCostOrSpawn','FourTotemsCreateColossusAndWrathConsumesAll','FreezingTotemWardInheritsDefenseAndDurationAtTwenty','FusionChoosesHighestLevelsAndEliteCapRejectsBeforeSacrifice','StellarHasteChangesOrderMovementAndDispelsOnlyGreaterSlow','KnightWardSharesOnceWithinRangeAndGuardianCounters','DualAndSingleDisciplinesExcludeEachOtherAndOffhandIsInvoked','RageRankSelectsBonusesAndChangesDefense','FuryCryUsesStrictHealthThresholdAndEnhancesExactlyTwoBonuses','MassSlowUsesSeparateSavesAndMovesFailedTargetsDownTheOrder','SixT2ClassesPresentAndReturnControl'):
        values=[v for k,v in result.items() if '.'+name in k]
        lines.append(f'- `{name}`　'+('，'.join(f'{v} × {n}' for v,n in Counter(values).items()) if values else '待验证'))
    for cls,(label,count) in CLASSES.items():
        rows=sorted((s for s in data['skills'].values() if s['id'].startswith('v04.'+cls+'.')),key=lambda s:s['source']['row'])
        assert len(rows)==count
        unit=data['units']['v04.class.'+cls]
        eq='、'.join(data['texts'][e['itemId']] for e in unit['equipment'])
        lines.extend(['',f'## {label} · {count} 技','',f'演武装备为{eq}。','',
          '| 源行 · 技能 | skill_code | 等级条款原文 | 调用、基础射程、费用 | 缺省字段 | 3D 模板 / 元素 | 三档引擎用例 |',
          '|---|---|---|---|---|---|---|'])
        for s in rows:
            d=s['source'];id=s['id']
            tier=next((line.strip() for line in data['texts'][id+'.description'].splitlines() if line.lstrip().startswith(('20级','10级'))),'原表无固定等级条款')
            items='、'.join(str(st.get('tag') or st['slot']) for st in s['steps'] if st['op']=='invokeItem') or '无'
            absent='、'.join(label for label,col in [('物品','调用物品'),('射程','主动效果射程'),('消耗','主动效果消耗')] if not d.get(col)) or '—'
            resource='纯被动' if not s['enabled'] else f'{s["actionCost"]} '+dict(primary='主',secondary='次',reaction='反应')[s['actionKind']]+f' / {s.get("mpPerLevel",0)}SL MP'
            actual=next((v for k,v in result.items() if k.endswith('Roster_'+id)), '待验证')
            row=[f'{d["row"]} {data["texts"][id]}',f'`{id}`',tier,f'{items} · {s["range"]:g} m · {resource}',absent if s['enabled'] else '被动无需主动字段',s['recipe']['template']+' / '+s['recipe']['element'],actual]
            lines.append('| '+' | '.join(map(cell,row))+' |')
    lines.extend(['','## 文件变更',''])
    paths=set(git('diff','--name-only',BASE,'--').decode('utf8').splitlines())
    paths.update(git('ls-files','--others','--exclude-standard').decode('utf8').splitlines())
    paths.add('Assets/_Project/CombatData/reports/M3_v04_skills_audit.md')
    if screenshot.exists():paths.add(screenshot.relative_to(ROOT).as_posix())
    external_meta=('Assets/_Project/CombatData.meta','Assets/_Project/Scripts/Editor/CombatData.meta')
    for name in sorted(paths):
        if '.m3-local~' not in name and not name.endswith('~'):lines.append(f'- `{name}`')
    lines.extend(['','## 写入范围核对',''])
    external=[name for name in external_meta if name in paths]
    if external:
        lines.append('以下两个 Unity 目录元文件在本轮实机复核前已经存在。契约验证器按所属目录检查其写权限。')
        lines.extend('- '+name for name in external)
    protected=['Assets/StreamingAssets/chapter1_release.json','Assets/_Project/Scripts/Runtime/UI','Assets/_Project/Scripts/Runtime/BattleVFX','Assets/_Project/Scripts/Runtime/Interior','Assets/_Project/Scripts/Runtime/BattleBridge','Assets/_Project/Scenes/Birchfold_Main.unity']
    touched=git('diff','--name-only',BASE,'--',*protected).decode('utf8').splitlines()
    lines.append('')
    if xml.exists() and menu_log:
        import sys
        validator=ROOT.parent/'00_studio/contracts/validate_contracts.py'
        validation=subprocess.check_output([sys.executable,'-B',str(validator),'--check-agent','04-combat','--repo','unity'],cwd=ROOT,encoding='utf8')
        assert 'CONTRACT VALIDATION PASSED' in validation and 'OWNERSHIP CHECK PASSED' in validation
        lines.append('已实跑 `validate_contracts.py --check-agent 04-combat --repo unity`。契约校验及 04-combat 写权限校验均通过。')
        lines.append('')
    lines.append('受保护路径与基线差异为 '+('、'.join(touched) if touched else '0 个文件')+'。工作簿及外部契约按只读输入使用。')
    (REPORT/'M3_v04_skills_audit.md').write_text('\n'.join(lines)+'\n',encoding='utf8')
if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--offline-xml',type=Path)
    args.add_argument('--menu-log',type=Path)
    options=args.parse_args()
    main(options.offline_xml,options.menu_log)

