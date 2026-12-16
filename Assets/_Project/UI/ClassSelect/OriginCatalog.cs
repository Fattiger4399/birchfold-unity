using System;
using System.Collections.Generic;

namespace Sin.BattleHud
{
    // UI projection of 00_studio/world_bible/systems/starting_classes.json.
    public sealed class Origin
    {
        public string Id { get; }
        public string Name { get; }
        public string EnglishName { get; }
        public string PortraitKey { get; }
        public string Summary { get; }
        public string Background { get; }
        public string PassiveName { get; }
        public string Passive { get; }
        public IReadOnlyList<int> Stats { get; }
        public IReadOnlyList<SkillSlotViewData> Skills { get; }

        internal string HeroKey { get; }
        internal string Role { get; }
        internal string Epigraph { get; }
        internal string ShortBackground { get; }
        internal int MoveMeters { get; }
        internal int FeaturedSkill { get; }

        internal Origin(string id, string name, string english, string portrait, string heroKey,
            string role, string epigraph, string shortBackground, int moveMeters, int featuredSkill,
            string summary, string background,
            string passiveName, string passive, int[] stats, params SkillSlotViewData[] skills)
        {
            Id = id;
            Name = name;
            EnglishName = english;
            PortraitKey = portrait;
            HeroKey = heroKey;
            Role = role;
            Epigraph = epigraph;
            ShortBackground = shortBackground;
            MoveMeters = moveMeters;
            FeaturedSkill = featuredSkill;
            Summary = summary;
            Background = background;
            PassiveName = passiveName;
            Passive = passive;
            Stats = Array.AsReadOnly(stats);
            Skills = Array.AsReadOnly(skills);
        }
    }

    public static class OriginCatalog
    {
        public static IReadOnlyList<Origin> All { get; } = Array.AsReadOnly(new[] {
            new Origin("class.gatekeeper", "守门人", "Gatekeeper", "Gatekeeper", "Hero_Gatekeeper",
                "风灯控场", "风灯未熄，旧誓犹在。", "背负北境旧誓的巡境人。封雪前，他要提灯走遍边村，查明异象，封住渗漏的水脉。", 8, 2,
                "元素控场与封口行者，借水/火/雷与暗紫污液的连锁地表反应掌控全局。",
                "背负北境旧誓、提暖油风灯巡境的行者。负责在封雪前替边陲村庄核查异象、断水脉并封堵渗漏。",
                "风灯定界", "每回合首次主动触发元素地表反应（水面传电、火水相消、暗紫爆燃或冲刷稀释）时，回复 2 点 MP；且自身站在水洼或蒸汽云中时，暗紫污痕持续回合 -1。",
                new[] { 100, 28, 19, 10, 10, 15 },
                new SkillSlotViewData("挥击", "不耗魔力的近身铁杖/短刃挥击，同时作为借机挥砍的反应招式。", 0, 2,
                    HudTrajectory.Line, HudActionKind.Primary),
                new SkillSlotViewData("水龙", "水流沿直线冲击，推开目标 2 米，使其湿透并在沿途铺设水道，可冲刷稀释暗紫污液。", 4, 12,
                    HudTrajectory.Line, HudActionKind.Primary, surfaceTags: new[] { "铺设水道", "冲刷稀释" }),
                new SkillSlotViewData("火球", "火球越过矮障，在落点引燃干枯麦茬并挂灼烧；碰到暗紫污液会直接引爆整片紫水。", 5, 14,
                    HudTrajectory.Arc, HudActionKind.Primary, surfaceTags: new[] { "火焰地表", "引燃麦茬", "暗紫爆燃" }),
                new SkillSlotViewData("连锁闪电", "消耗副行动施放，击中后向 5 米内另一目标弹射 1 次，并令相连水域瞬间传电。", 5, 12,
                    HudTrajectory.Line, HudActionKind.Secondary, surfaceTags: new[] { "雷击", "感电水泊", "水面传电" })),
            new Origin("class.bailiff", "裁债审计", "Sin-Auditor / Bailiff", "Class_Bailiff", "Hero_Bailiff",
                "铁印判罪", "纸上有名，铁上有债。", "从领主账房走出的行脚审计。他背着铁皮账匣，沿村收取冬税，查扣违禁品。", 7, 1,
                "重装近战与强制位移专家，擅长卡位、将敌人撞进危险地表并吃满借机挥砍。",
                "原属领地教会或封君账房的行脚审计，背铁皮账匣、持断罪铁杖收冬税与查扣违禁物；习惯用实物账本说话。",
                "不赊旧账", "每当成功触发「借机挥砍」或击倒带有「定罪」标记的目标时，回复 8 点生命，并使下一次移动距离 +2 米。",
                new[] { 122, 20, 15, 8, 15, 8 },
                new SkillSlotViewData("重杖劈击", "沉重的近战物理劈击；若目标处于「麻痹」或「灼烧」状态，无视一半斩击防御并追加额外伤害。", 0, 2,
                    HudTrajectory.Line, HudActionKind.Primary),
                new SkillSlotViewData("画地为牢", "以铁杖横扫重击并将目标强制撞退 2 米（可精准推入火海、感电水泊或阻断包抄），同时使自身本回合反应行动次数 +1。", 3, 2,
                    HudTrajectory.Line, HudActionKind.Primary, surfaceTags: new[] { "火焰地表", "感电水泊" }),
                new SkillSlotViewData("铁印定罪", "消耗副行动，为一名敌人盖上 2 回合「定罪」印记：降低其造成伤害，并令所有友军攻击该目标时暴击率提升。", 3, 8,
                    HudTrajectory.Line, HudActionKind.Secondary),
                new SkillSlotViewData("封蜡油瓶", "抛掷封蜡松脂油火瓶，在小范围点燃地面并挂「灼烧」，无需高魔力即可引燃干枯麦茬或引爆暗紫污液。", 4, 10,
                    HudTrajectory.Arc, HudActionKind.Primary, surfaceTags: new[] { "火焰地表", "引燃麦茬", "暗紫爆燃" })),
            new Origin("class.woodsman", "巡林猎户", "Apothecary-Hunter / Woodsman", "Class_Woodsman", "Hero_Woodsman",
                "林间狙杀", "叶落有声，林中无影。", "她常年在东北云杉林采药、设伏。蹄印的深浅、草叶的卷边，都能告诉她祸从何来。", 10, 1,
                "高先攻远程游击与乡土解秽专家，抢占快速阶段先手、精准点爆地表并清污解毒。",
                "常年钻东北云杉林采止血草、下猎夹防狼的北境巡林人；凭蹄印、卷边草叶与风向即可断定林地祸源。",
                "头霜先觉", "首回合额外获得先攻优势（稳入快速阶段），且每场战斗首次脱离敌人近战范围时不触发借机挥砍。",
                new[] { 88, 24, 25, 15, 12, 9 },
                new SkillSlotViewData("猎弓点射", "零消耗中远程精准射击，高暴击率；若目标位于蒸汽云外缘或处于异常状态，追加精准穿刺伤害。", 0, 14,
                    HudTrajectory.Line, HudActionKind.Primary, surfaceTags: new[] { "蒸汽云边缘" }),
                new SkillSlotViewData("松明火箭", "射出裹着引火松明的箭矢，在小半径（1.8m）内精准引燃干枯麦茬或点爆暗紫污液，低蓝耗且不易误伤友军。", 3, 14,
                    HudTrajectory.Line, HudActionKind.Primary, surfaceTags: new[] { "火焰地表", "引燃麦茬", "暗紫爆燃" }),
                new SkillSlotViewData("生石灰粉", "消耗副行动泼撒干燥生石灰，立即清除范围内友军的「污痕」与「湿透」，并使落点小片暗紫污液固化中和（专克污液喷吐者）。", 3, 6,
                    HudTrajectory.Arc, HudActionKind.Secondary, surfaceTags: new[] { "暗紫污液", "冲刷稀释" }),
                new SkillSlotViewData("断筋猎索", "抛掷沉重猎索缠住敌方双腿，造成物理伤害并大幅削减其移动力 2 回合，完美风筝高先攻失心农夫。", 4, 10,
                    HudTrajectory.Arc, HudActionKind.Primary)),
            new Origin("class.ash_penitent", "解秽祝史", "Ash-Penitent / Exorcist-Clerk", "Class_AshPenitent", "Hero_AshPenitent",
                "净秽转嫁", "丧钟为谁而鸣，我便替谁受苦。", "不受教区待见的乡间记丧祝史。她以灶灰、冷水和一口灰铜丧钟，为生者偿还阴债。", 8, 1,
                "净水续航与「以身承罪」转伤专家，吸走队友负面状态反哺自身暗影法术。",
                "被正统教区边缘化的乡土记丧司铎与祝史，不懂高阶圣光奇迹，只凭灶灰、冷水与灰铜丧钟替活人过阴债、替村庄压余煞。",
                "承负之器", "自身每背负 1 种负面状态（污痕/灼烧/麻痹），法术强度（MAG）临时提升 15%，且免疫暗紫污液引发的失心狂乱。",
                new[] { 96, 32, 17, 9, 8, 16 },
                new SkillSlotViewData("盐杖敲击", "以裹着粗盐布条的木杖近身敲击；若命中带「污痕」的目标，抽取一缕污气为自身回复 3 点 MP。", 0, 2,
                    HudTrajectory.Line, HudActionKind.Primary),
                new SkillSlotViewData("净水洒扫", "洒出祝祷寒水，回复小范围友军生命并洗去「灼烧」与「污痕」，同时铺设洁净水洼冲淡地表暗紫污液。", 4, 10,
                    HudTrajectory.Line, HudActionKind.Primary, surfaceTags: new[] { "铺设水道", "冲刷稀释", "火水相消" }),
                new SkillSlotViewData("代受其咎", "招牌副行动技能：将一名友军身上的「污痕/灼烧/麻痹」全部转移至自身，每承接 1 种状态便使自己下一次法术附加高额暗影原始伤害。", 3, 10,
                    HudTrajectory.Line, HudActionKind.Secondary),
                new SkillSlotViewData("灰铜丧钟", "摇响灰铜丧钟造成中远程暗影震击；若目标处于「湿透」或带「污痕」，追加额外暗影痛击并有几率令其陷入「麻痹」。", 5, 11,
                    HudTrajectory.Line, HudActionKind.Primary))
        });

        // Legacy BattleHudState supplies localized names only. Explicit metadata always wins.
        internal static SkillSlotViewData FindSkill(string name)
        {
            foreach (var origin in All)
                foreach (var skill in origin.Skills)
                    if (skill.Name == name) return skill;
            return null;
        }
    }
}
