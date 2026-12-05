"""Generate the final audit from the workbook, baseline Git objects, Unity XML and real capture."""
import argparse
from collections import Counter
import re
import sys
import xml.etree.ElementTree as ET
from PIL import Image
from audit_v04_m3 import DATA, REPORT, ROOT, ROSTER, SHEET, git, digest, cell, cases
from compile_v04_m4 import CLASSES
from v04_dsl import read_sheets
import json
import subprocess
from pathlib import Path

BASE='001152d'
OUTPUT=REPORT/'M4_v04_skills_audit.md'
XML=REPORT/'M4_V04_EditMode.xml'
SCREEN=ROOT/'VerificationRenders/BattleGym/05_BattleGym_V04_M4.png'
ALLOWED=('Assets/_Project/CombatData/','Assets/_Project/Scripts/Runtime/BattleCore/','Assets/_Project/Scripts/Runtime/BattleUnity/',
         'Assets/_Project/Scripts/Editor/CombatData/','Assets/_Project/Tests/EditMode/BattleCore/','Assets/_Project/Tests/EditMode/BattleUnity/')

def main(menu_log):
    book=dict(read_sheets(SHEET))
    data=json.loads(ROSTER.read_text('utf-8'))
    old=json.loads(git('show',BASE+':'+ROSTER.relative_to(ROOT).as_posix()))
    for table in ('skills','items','units','statuses','texts','formulas'):
        assert all(data[table].get(key)==row for key,row in old[table].items()),table
    assert old['practiceUnits']==data['practiceUnits'] and set(old['tags'])<=set(data['tags'])
    rows=[s for k,s in data['skills'].items() if k not in old['skills']]
    assert len(rows)==145 and len(old['skills'])==378 and len({s['skill_code'] for s in data['skills'].values()})==523
    for s in rows:
        d=s['source']
        assert dict(book[d['sheet']])[d['row']]=={k:v for k,v in d.items() if k not in ('sheet','row')}
    baseline=cases(REPORT/'M3_V04_EditMode.xml')
    run=ET.parse(XML).getroot()
    results=cases(XML)
    assert len(baseline)==571 and all(results.get(k)=='Passed' for k in baseline)
    assert len(results)==int(run.get('total'))==int(run.get('passed')) and all(v=='Passed' for v in results.values())
    assert 'BattleGym build and repeat validation passed' in menu_log.read_text('utf8',errors='replace')
    templates=Counter(s['recipe']['template'] for s in rows)
    colors=Counter(s['recipe']['element'] for s in rows)
    assert (len(templates),len(colors))==(6,9)
    with Image.open(SCREEN) as im:
        w,h=im.size
        rgb=im.convert('RGB')
        shades=len(rgb.getcolors(w*h))
        entropy=rgb.convert('L').entropy()
        assert (w,h)==(1600,900) and shades>40 and entropy>1
    tally=Counter('纯被动' if not s['enabled'] else '反应' if s['actionKind']=='reaction' else '主动' for s in rows)
    def fmt(counts):return '、'.join(f'{k} {v}' for k,v in counts.items())
    lines=['# M4 逐技能验收','',
        f'V0.4 的 20 个完整职业与通用表共 523/523 技。M1 为 126 技，M2 为 96 技，M3 为 156 技，M4 为 145 技。本期含{fmt(tally)}。原《罪孽》四职业另计。',
        '',f'只读工作簿 SHA-256 为 `{digest(SHEET)}`。已按首行列名回读六张表，逐行核对行号、原字段、被动和主动文本。狙击手、禁制学家、火炮工匠均未新增技能。',
        '',f'Git 基线 `{BASE}` 的 378 条技能和全部既有状态、物品、单位、公式、本地化条目均逐值相等。原演武预置单位列表相等，原标签集完整保留。第一章发布包 SHA-256 为 `{digest(ROOT/"Assets/StreamingAssets/chapter1_release.json")}`。',
        '','## Unity 验收','',
        f'- EditMode XML 记录 {len(results)} 项通过，失败 0、跳过 0。按完整测试名匹配 M3 XML 的 571/571 项。本次新增 {len(results)-571} 项。正式文件为 `{XML.name}`。',
        '- 145 个逐技用例各跑 SL 1、10、20，共 435 个组合。纯被动用真实装备激活，主动与反应用公共预览和提交入口执行。形态、观察、乐理等级与蓄能等前置条件在合法施放用例中独立准备。专项断言另验资源拒绝、真实成长和状态清除。',
        f'- 六套演出模板的技能数为{fmt(templates)}。九种配色的技能数为{fmt(colors)}。',
        f'- 通过菜单连续生成两次，逐字节相同，非活动节点在内的 Missing Script 为 0。场景 SHA-256 为 `{digest(DATA/"Scenes/BattleGym.unity")}`。',
        f'- 六个新职业在 Play Mode 启动、切 SL 20、六槽翻页、补给和播放演出后交还控制权。实机截图为吟游诗人施放希望组曲，{w} × {h}，{SCREEN.stat().st_size} 字节，{shades} 种 RGB，灰度熵 {entropy:.3f} bit。SHA-256 为 `{digest(SCREEN)}`。',
        '','## 编译与战斗约定','',
        '- 米制 XZ 平面按 1 格 = 1.5 m 计算。缺省自身 1 格、近战 2 格、法术或友方辅助 8 格。文本明确说明位移的行动按相应格数换算。默认单体 1、群体 4，逐技表列基础射程与原文里的等级增量。',
        '- 以行内目标、资源和调用物品为先。缺失消耗时使用 1 个主要动作或 1 个反应动作，法术按 4 × SL MP，武技为 0。显式写出动作但未写 MP 时计 0。纯被动无施放成本。物品按主手、法器或指定标签调用。',
        '- 131 行明示 20 级，2 行继承 10 级条款，12 行没有固定等级质变，保留其常驻、成长或姿态机制。费用均为装备、被动、地表修正前的数值。',
        '- 自然化身按原表永久被动及强度门槛建模，依次解锁高等、完满形态技能。四种假面互斥。树人采用独立的演武基础面板。自然领域按原表的环境优先级解析，未提供环境特征的位置使用原文兜底。干麦在演武场中视为草地，水与电水视为水域。空间扩展使用相邻的 1.5 m 足迹。',
        '- 组曲等状态跟随受益者并按轮生效。相互矛盾的原文以具体效果为准，例如勇气组曲使用闪避和抵抗，星空护盾在鬼武者表中作用于自身。伊甸护盾按原文在 SL 20 使用 10 轮与额外容量，低等级持续到战斗结束。',
        '- 刺杀连段保留原文的攻击次数，以潜匿观察、指名、位移突刺和终结衔接。手枪狙杀按手枪标签调用。魔剑解放依次结算武器命中和独立魔法抵抗。激昂交响曲的雷电色仅为演出配色。',
        '','## 专项用例','']
    for key in sorted(set(results)-set(baseline)):
        if '.Roster_v04.' not in key:lines.append(f'- `{key}`　通过')
    lines+=['','## 实现依据','',f'以下符号位于基线 `{BASE}` 后的未提交工作树。行号由当前源码定位。','']
    code_dir='Assets/_Project/Scripts/'
    for file,symbol in [
        ('Editor/CombatData/v04_dsl.py','def read_sheets('),('Editor/CombatData/compile_v04_m4.py','def add_m4('),
        ('Runtime/BattleCore/Rules/FormRules.cs','internal bool StatusEnabled('),('Runtime/BattleCore/Rules/FormRules.cs','void GrowTerritory('),
        ('Runtime/BattleCore/Rules/BattleOps.cs','void RoundTick('),('Runtime/BattleCore/Rules/BattleOps.cs','void Attack('),
        ('Runtime/BattleCore/Rules/FormRules.cs','void AddCharge('),('Runtime/BattleCore/Rules/FormRules.cs','void FormOp('),
        ('Runtime/BattleUnity/BattleGym.cs','public void Restart('),('Runtime/BattleUnity/BattleUnitView.cs','void SyncAppearance(')]:
        path=code_dir+file
        line=next(i for i,text in enumerate((ROOT/path).read_text('utf8').splitlines(),1) if symbol in text)
        lines.append(f'- `{path}:{line}`　`{symbol.split()[-1].rstrip("(")}`')
    lines+=['','回合开始与结束由 `RoundTick` 对各单位分派 `on:roundStart`、`on:roundEnd`。形态按钮、属性及外观读取同一状态。固定米制地表保留原有七种枚举，技能区域记录创建者、覆盖范围与剩余轮次。']
    for cls,label in CLASSES.items():
        skills=sorted((s for s in rows if s['source']['sheet']==label),key=lambda s:s['source']['row'])
        gear='、'.join(data['texts'][e['itemId']] for e in data['units']['v04.class.'+cls]['equipment'])
        lines+=['',f'## {label} · {len(skills)} 技','',f'演武装备为{gear}。','',
                '| 原表行与技能 | skill_code | 等级条款原文 | 动作、基础消耗与射程 | 物品调用与缺省字段 | 3D 模板与色系 | SL 1/10/20 |','|---|---|---|---|---|---|---|']
        for s in skills:
            d=s['source'];key=s['id']
            assert re.fullmatch(r'v04\.[a-z]+\.[a-z_]+',key)
            check=next((v for k,v in results.items() if k.endswith('.Roster_'+key)),None)
            assert check=='Passed',key
            clause=next((line for line in data['texts'][key+'.description'].splitlines() if line.lstrip().startswith(('20级','10级'))),'原表无固定等级条款')
            invocation='、'.join(st.get('tag') or st['slot'] for st in s['steps'] if st['op']=='invokeItem') or '无'
            missing='、'.join(title for title,col in [('消耗','主动效果消耗'),('射程','主动效果射程'),('物品','调用物品')] if not d.get(col))
            cost=('主' if s['actionKind']=='primary' else '次' if s['actionKind']=='secondary' else '反应')+f' × {s["actionCost"]}，{s.get("mpPerLevel",0)}SL MP'
            if 'extraMp' in s:cost+='，SL20 另付 2SL MP'
            if 'hpCostFraction' in s:cost+='，另付最大 HP/MP 各 25%'
            fields=[str(d['row'])+' '+data['texts'][key],'`'+key+'`',clause,cost+f'，{s["range"]:g} m' if s['enabled'] else '纯被动',
                invocation+('，原表缺'+missing if missing else '，原表已填') if s['enabled'] else '见装备激活条件',
                s['recipe']['template']+' / '+s['recipe']['element'],'通过']
            lines.append('| '+' | '.join(map(cell,fields))+' |')
    paths=set(git('diff','--name-only',BASE).decode().splitlines())|set(git('ls-files','--others','--exclude-standard').decode().splitlines())
    paths={p for p in paths if '/M4Work~/' not in p}
    paths.update([OUTPUT.relative_to(ROOT).as_posix(),OUTPUT.relative_to(ROOT).as_posix()+'.meta',SCREEN.relative_to(ROOT).as_posix()])
    assert all(p.startswith(ALLOWED) or ROOT/p==SCREEN for p in paths)
    assert not git('diff',BASE,'--','Assets/StreamingAssets/chapter1_release.json')
    check=subprocess.check_output([sys.executable,'-B',str(ROOT.parent/'00_studio/contracts/validate_contracts.py'),'--check-agent','04-combat','--repo','unity'],cwd=ROOT,text=True)
    assert 'CONTRACT VALIDATION PASSED' in check and 'OWNERSHIP CHECK PASSED' in check
    lines+=['','## 写入范围与文件清单','','契约和 04-combat 归属检查通过。截图由仓库现有忽略规则管理，另行核对授权路径。以下源文件为基线后的未提交改动。','']
    lines.extend(f'- `{p}`' for p in sorted(paths))
    OUTPUT.write_bytes(('\n'.join(lines)+'\n').encode('utf8'))
    print(f'{OUTPUT.name}: {len(rows)} skills, {len(results)} passing cases')

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('menu_log',type=Path)
    main(parser.parse_args().menu_log)
