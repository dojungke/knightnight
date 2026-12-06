using System;
using System.Collections.Generic;
using System.Linq;

namespace TurnBattle
{
    public enum AllyRole { Other, Sharpshooter, Mage, Spellblade, Knight, WhiteMage, Rogue, Breaker, Tactician }
    public enum SkillTag { None, Snipe, Burst, Suppress, Lightning, Fireball, Staff, Slash, KnightStrike, Clash, VitalStab, TwinSlash, DaggerThrow, Crush, Fracture, TacticShot, FieldAid, ManaBolt, Pierce, Ambush, Meteor, TimeAcceleration }
    public enum PassiveId { Harmony, FireMastery, SwordMastery, SharpBlade, StrongStrike, Counterattack, Precision, RapidFire, ExploitOpening, BurningFlame, LightningMastery, SolidStaff, Toughness, AttackTraining, Preparation, VictoryJoy, Pursuit, Captain, HealingEcho, WhiteStaff, WhiteRest, DeepWound, TwinMastery, DaggerMastery, CrushMastery, FractureMastery, BreakRecovery, AidMastery, TacticMastery, TacticRest, ManaHeart, Momentum, Stealth, Guardian, Overdrive, Empower, Cover, Haste, IseinEye, Execution, TwinDaggers }
    public enum PassiveRarity { Common, Uncommon, Rare, Epic, Legendary }
    public sealed class PassiveDefinition
    {
        public readonly PassiveId id;
        public readonly AllyRole role;
        public readonly PassiveRarity rarity;
        public readonly string name, description;
        public string RarityName => RarityLabel(rarity);
        public string DisplayName => "[" + RarityName + "] " + name;
        public static string RarityLabel(PassiveRarity rarity)
        {
            switch (rarity) { case PassiveRarity.Common: return "일반"; case PassiveRarity.Uncommon: return "일반"; case PassiveRarity.Rare: return "희귀"; case PassiveRarity.Epic: return "영웅"; case PassiveRarity.Legendary: return "전설"; default: throw new ArgumentOutOfRangeException(nameof(rarity)); }
        }
        public PassiveDefinition(PassiveId id, AllyRole role, string name, string description, PassiveRarity rarity) { this.id = id; this.role = role; this.name = name; this.description = description; this.rarity = rarity; }
    }
    public static class PassiveCatalog
    {
        public static readonly PassiveDefinition[] All = {
            new PassiveDefinition(PassiveId.Harmony, AllyRole.Spellblade, "조화", "마법 부여를 최대 2개까지 동시에 유지합니다.", PassiveRarity.Legendary),
            new PassiveDefinition(PassiveId.FireMastery, AllyRole.Spellblade, "불꽃 강화", "불 부여 중 배기의 추가 피해가 2 증가합니다.", PassiveRarity.Rare),
            new PassiveDefinition(PassiveId.SwordMastery, AllyRole.Spellblade, "검술 연마", "배기의 기본 피해가 1 증가합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.SharpBlade, AllyRole.Knight, "날카로운 검", "카드로 적 체력에 피해를 줄 때 출혈 1을 부여합니다.", PassiveRarity.Legendary),
            new PassiveDefinition(PassiveId.StrongStrike, AllyRole.Knight, "강한 일격", "기사의 일격의 기본 피해가 3 증가합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.Guardian, AllyRole.Knight, "수호자", "격돌의 추가 피해가 모든 공격 기술에 적용됩니다. 단일 공격 기술의 대상이 자신으로 변경됩니다.", PassiveRarity.Rare),
            new PassiveDefinition(PassiveId.IseinEye, AllyRole.Sharpshooter, "이세인의 눈", "매 턴 처음 받는 적의 공격을 회피합니다.", PassiveRarity.Legendary),
            new PassiveDefinition(PassiveId.Precision, AllyRole.Sharpshooter, "마무리", "체력이 절반 이하인 적에게 저격 피해가 5 증가합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.RapidFire, AllyRole.Sharpshooter, "3연사", "난사가 총 3번 발동합니다.", PassiveRarity.Epic),
            new PassiveDefinition(PassiveId.Cover, AllyRole.Sharpshooter, "엄호", "아군이 적 기술을 파괴하면 해당 적의 본체에 피해 5를 줍니다.", PassiveRarity.Epic),
            new PassiveDefinition(PassiveId.SolidStaff, AllyRole.Mage, "단단한 지팡이", "지팡이 치기의 기본 피해가 1 증가합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.ManaHeart, AllyRole.Mage, "마나하트", "마나를 2 보유한 상태로 전투를 시작합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.Overdrive, AllyRole.WhiteMage, "오버드라이브", "다른 아군에게 가속마법 사용 시 자신의 스킬을 1장 뽑습니다.", PassiveRarity.Rare),
            new PassiveDefinition(PassiveId.Empower, AllyRole.WhiteMage, "강화", "회복마법을 받은 아군에게 힘 2를 부여합니다.", PassiveRarity.Epic),
            new PassiveDefinition(PassiveId.TwinDaggers, AllyRole.Rogue, "쌍단검", "단검 투척이 같은 대상에게 2회 공격합니다.", PassiveRarity.Legendary),
            new PassiveDefinition(PassiveId.DeepWound, AllyRole.Rogue, "깊은 상처", "출혈이 부여된 적에게 단검 투척의 피해가 3 증가합니다.", PassiveRarity.Epic),
            new PassiveDefinition(PassiveId.Momentum, AllyRole.Rogue, "흐름타기", "적 처치나 적 스킬 파괴 시 단검 투척 1장을 손으로 가져옵니다.", PassiveRarity.Epic),
            new PassiveDefinition(PassiveId.Stealth, AllyRole.Rogue, "은신", "매 턴 처음 사용하는 스킬은 2배의 피해를 가합니다.", PassiveRarity.Rare),
            new PassiveDefinition(PassiveId.CrushMastery, AllyRole.Breaker, "강력한 분쇄", "분쇄의 기본 피해가 2 증가합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.FractureMastery, AllyRole.Breaker, "균열 확장", "균열의 적 스킬 피해가 2 증가합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.BreakRecovery, AllyRole.Breaker, "파괴의 기세", "적 스킬을 파괴할 때 체력을 1 회복합니다.", PassiveRarity.Epic),
            new PassiveDefinition(PassiveId.AidMastery, AllyRole.Tactician, "숙련된 응급 처치", "응급 처치의 회복량이 2 증가합니다.", PassiveRarity.Rare),
            new PassiveDefinition(PassiveId.TacticMastery, AllyRole.Tactician, "정밀 견제", "견제 사격의 기본 피해가 1 증가합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.TacticRest, AllyRole.Tactician, "전투 정비", "전투 승리 시 자신의 체력을 2 회복합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.Toughness, AllyRole.Other, "강인함", "최대 체력이 5 증가하고 체력을 5 회복합니다.", PassiveRarity.Rare),
            new PassiveDefinition(PassiveId.AttackTraining, AllyRole.Other, "공격 연마", "피해를 주는 카드의 기본 피해가 1 증가합니다.", PassiveRarity.Epic),
            new PassiveDefinition(PassiveId.VictoryJoy, AllyRole.Other, "재정비", "전투 승리 시 체력을 5 회복합니다.", PassiveRarity.Common),
            new PassiveDefinition(PassiveId.Pursuit, AllyRole.Other, "성취", "직접 적을 처치할 때마다 체력을 5 회복합니다.", PassiveRarity.Rare),
            new PassiveDefinition(PassiveId.Haste, AllyRole.Other, "신속", "매 턴 자신의 스킬을 1장 추가로 뽑습니다.", PassiveRarity.Epic),
            new PassiveDefinition(PassiveId.Captain, AllyRole.Other, "대장", "최대 체력이 10 증가하고, 승리 시 경험치를 1 더 얻고 매 턴 카드를 1장 더 뽑습니다.", PassiveRarity.Legendary)
        };
        public static bool AppliesTo(PassiveDefinition passive, AllyRole role) => passive.role == AllyRole.Other || passive.role == role || ((passive.id == PassiveId.ManaHeart || passive.id == PassiveId.SolidStaff) && role == AllyRole.WhiteMage);
        public static IEnumerable<PassiveDefinition> Available(AllyState ally) => All.Where(p => p.id != PassiveId.Captain && p.id != PassiveId.TwinMastery && AppliesTo(p, ally.definition.role) && !ally.HasPassive(p.id));
        public static PassiveDefinition Find(PassiveId id) => All.First(p => p.id == id);
        public static PassiveDefinition FindByName(string name) => All.FirstOrDefault(p => p.name == name);
    }
    public enum ActiveUpgradeKind { Add, Enhance, Exchange }
    public sealed class ActiveUpgradeOption
    {
        public readonly ActiveUpgradeKind kind;
        public readonly int skillIndex;
        public readonly SkillDefinition original;
        public readonly SkillDefinition addedSkill;
        public readonly string name, description;
        public PassiveRarity rarity => kind == ActiveUpgradeKind.Add && addedSkill != null && (addedSkill.tag == SkillTag.Meteor || addedSkill.tag == SkillTag.TimeAcceleration) ? PassiveRarity.Legendary : kind == ActiveUpgradeKind.Enhance ? PassiveRarity.Common : kind == ActiveUpgradeKind.Exchange && original != null && original.tag == SkillTag.KnightStrike ? PassiveRarity.Epic : PassiveRarity.Rare;
        public string DisplayName => "[" + PassiveDefinition.RarityLabel(rarity) + "] " + name;
        public ActiveUpgradeOption(ActiveUpgradeKind kind, int index, SkillDefinition original, string name, string description, SkillDefinition addedSkill = null)
        { this.kind = kind; skillIndex = index; this.original = original; this.name = name; this.description = description; this.addedSkill = addedSkill; }
        public static int DamageIncrease(SkillDefinition skill) => skill != null && (skill.tag == SkillTag.Fireball || skill.tag == SkillTag.Burst) ? 2 : 3;
        public SkillDefinition CreateSkill()
        {
            if (kind == ActiveUpgradeKind.Add) return addedSkill?.Copy();
            if (kind == ActiveUpgradeKind.Enhance) { var improved = original.Copy(); improved.name = original.name + "+"; int increase = DamageIncrease(original); improved.damage += increase; improved.damageEnhanced = true; improved.description = original.description + "\n강화: 기본 피해 +" + increase; return improved; }
            if (original.tag == SkillTag.KnightStrike && original.bodyDamageOnActionBreak > 0)
            {
                var strike = original.Copy(); strike.name = "새로운 세상의 시작을 알리는 종을 친 바람"; strike.damage = 15;
                strike.description = "15의 피해를 준다. 이 공격으로 적 스킬을 파괴하거나 적을 처치하면 이 카드를 한 장 손으로 가져온다.";
                strike.gainCopyOnActionBreak = false; strike.bodyDamageOnActionBreak = 0; strike.gainCopyOnActionBreakOrKill = true; return strike;
            }
            var slash = original.Copy(); slash.name = "깊게 배기"; slash.damage = 8; slash.description = "8의 피해를 주고 출혈 1을 부여한다. 배기 스킬로 취급한다.";
            slash.statusApplications = new List<StatusApplication> { new StatusApplication { kind = StatusKind.Bleed, target = StatusApplicationTarget.SelectedEnemy, amount = 1 } };
            return slash;
        }
    }
    public static class ActiveUpgradeCatalog
    {
        public static List<ActiveUpgradeOption> Available(AllyState ally)
        {
            var options = new List<ActiveUpgradeOption>();
            if (ally.definition.role == AllyRole.Spellblade && !ally.OwnedSkills.Any(s => s != null && s.kind == AllySkillKind.EnchantLightning))
                options.Add(new ActiveUpgradeOption(ActiveUpgradeKind.Add, -1, null, "스킬 획득: 마법 부여(전기)", "전기 마법 부여 카드를 한 장 추가합니다.", BattleConfig.CreateLightningEnchantment()));
            if (ally.definition.role == AllyRole.WhiteMage && !ally.OwnedSkills.Any(s => s != null && s.tag == SkillTag.TimeAcceleration))
                options.Add(new ActiveUpgradeOption(ActiveUpgradeKind.Add, -1, null, "스킬 획득: 시간 가속", "적의 턴을 건너뛰고 아군의 턴을 다시 시작합니다. 전투마다 1회.", BattleConfig.CreateTimeAcceleration()));
            if (ally.definition.role == AllyRole.Mage && !ally.OwnedSkills.Any(s => s != null && s.tag == SkillTag.Meteor))
                options.Add(new ActiveUpgradeOption(ActiveUpgradeKind.Add, -1, null, "스킬 획득: 메테오", "마나 3을 소모해 모든 적에게 피해 20과 화상 10을 부여합니다.", BattleConfig.CreateMeteor()));
            if ((ally.definition.role == AllyRole.Mage || ally.definition.role == AllyRole.WhiteMage) && !ally.OwnedSkills.Any(s => s != null && s.tag == SkillTag.ManaBolt))
                options.Add(new ActiveUpgradeOption(ActiveUpgradeKind.Add, -1, null, "스킬 획득: 마탄", "피해 8. 마나를 1씩 소모하며 무작위 대상에게 반복 공격하는 카드 1장을 추가합니다.", BattleConfig.CreateManaBolt()));
            if (ally.definition.role == AllyRole.Sharpshooter && !ally.OwnedSkills.Any(s => s != null && s.tag == SkillTag.Pierce))
                options.Add(new ActiveUpgradeOption(ActiveUpgradeKind.Add, -1, null, "스킬 획득: 관통", "피해 8. 적 스킬에 사용하면 본체에도 같은 피해를 추가로 가합니다.", BattleConfig.CreatePierce()));
            for (int i = 0; i < ally.OwnedSkills.Count; i++)
            {
                var skill = ally.OwnedSkills[i]; if (skill == null) continue;
                if (skill.damage > 0 && !skill.damageEnhanced) options.Add(new ActiveUpgradeOption(ActiveUpgradeKind.Enhance, i, skill, "강화: " + skill.name, "" + skill.name + " 카드 1장의 기본 피해를 " + ActiveUpgradeOption.DamageIncrease(skill) + " 증가시킵니다. 카드당 한 번만 가능합니다."));
                if (skill.tag == SkillTag.Slash && skill.name == "배기") options.Add(new ActiveUpgradeOption(ActiveUpgradeKind.Exchange, i, skill, "배기 강화", "배기 1장을 깊게 배기로 교체합니다. 피해 8, 출혈 1. 배기로 취급합니다."));
                if (skill.tag == SkillTag.KnightStrike && skill.bodyDamageOnActionBreak > 0) options.Add(new ActiveUpgradeOption(ActiveUpgradeKind.Exchange, i, skill, "기사의 일격 강화", "기사의 일격 1장을 새로운 세상의 시작을 알리는 종을 친 바람으로 교체합니다. 피해 15. 적 스킬 파괴 또는 처치 시 이 카드를 1장 손에 얻습니다."));
            }
            return options;
        }
    }
    public sealed class DraftChoice
    {
        public readonly PassiveDefinition passive;
        public readonly ActiveUpgradeOption active;
        public DraftChoice(PassiveDefinition value) { passive = value; }
        public DraftChoice(ActiveUpgradeOption value) { active = value; }
        public PassiveRarity Rarity => passive != null ? passive.rarity : active.rarity;
        public string DisplayName => passive != null ? passive.DisplayName : active.DisplayName;
        public string Description => passive != null ? passive.description : active.description;
    }
    public sealed class PassiveDraft
    {
        readonly IRandomSource random;
        readonly Queue<(AllyState ally, bool passiveOnly)> pending = new Queue<(AllyState, bool)>();
        readonly List<PassiveDefinition> options = new List<PassiveDefinition>();
        readonly List<ActiveUpgradeOption> activeOptions = new List<ActiveUpgradeOption>();
        readonly List<DraftChoice> choices = new List<DraftChoice>();
        public AllyState ChoosingAlly { get; private set; }
        public IReadOnlyList<PassiveDefinition> Options => options;
        public IReadOnlyList<ActiveUpgradeOption> ActiveOptions => activeOptions;
        public IReadOnlyList<DraftChoice> Choices => choices;
        public bool IsChoosing => ChoosingAlly != null;
        public bool IsInitialPassiveChoice { get; private set; }
        public PassiveDraft(IRandomSource random) { this.random = random; }
        public void GrantExperience(AllyState ally, int amount)
        {
            int levels = ally.GainExperience(amount);
            for (int i = 0; i < levels; i++) pending.Enqueue((ally, false));
        }
        public void QueueInitialPassiveChoice(AllyState ally) { if (ally != null) pending.Enqueue((ally, true)); }
        public void BeginNext()
        {
            ChoosingAlly = null; IsInitialPassiveChoice = false; options.Clear(); activeOptions.Clear(); choices.Clear();
            while (pending.Count > 0)
            {
                var request = pending.Dequeue(); var ally = request.ally;
                IsInitialPassiveChoice = request.passiveOnly;
                var pool = PassiveCatalog.Available(ally).Select(p => new DraftChoice(p)).ToList();
                if (!request.passiveOnly) pool.AddRange(ActiveUpgradeCatalog.Available(ally).Select(a => new DraftChoice(a)));
                ChoosingAlly = ally;
                if (pool.Count == 0) { ChoosingAlly = null; continue; }
                int[] weights = { 75, 0, 15, 8, 2 };
                while (pool.Count > 0 && choices.Count < 3)
                {
                    int total = 0;
                    for (int r = 0; r < weights.Length; r++) if (pool.Any(c => (int)c.Rarity == r)) total += weights[r];
                    int roll = random.Range(total), rarity = 0;
                    for (; rarity < weights.Length; rarity++)
                    {
                        if (!pool.Any(c => (int)c.Rarity == rarity)) continue;
                        if (roll < weights[rarity]) break;
                        roll -= weights[rarity];
                    }
                    var tier = pool.Where(c => (int)c.Rarity == rarity).ToList();
                    var choice = tier[random.Range(tier.Count)];
                    choices.Add(choice);
                    if (choice.passive != null) options.Add(choice.passive); else activeOptions.Add(choice.active);
                    pool.Remove(choice);
                }
                return;
            }
        }
        public bool Choose(PassiveId id)
        {
            if (!IsChoosing || !options.Any(p => p.id == id)) return false;
            ChoosingAlly.Learn(id); BeginNext(); return true;
        }
        public bool ChooseActive(int index, out AllyState ally, out ActiveUpgradeOption option, out SkillDefinition replacement)
        {
            ally = ChoosingAlly; option = null; replacement = null;
            if (!IsChoosing || index < 0 || index >= activeOptions.Count) return false;
            option = activeOptions[index];
            if (option.kind == ActiveUpgradeKind.Add && (option.addedSkill == null || (option.addedSkill.kind == AllySkillKind.EnchantLightning && (ally.definition.role != AllyRole.Spellblade || ally.OwnedSkills.Any(s => s != null && s.kind == AllySkillKind.EnchantLightning))))) return false;
            if (option.kind == ActiveUpgradeKind.Add && option.addedSkill.tag == SkillTag.TimeAcceleration && (ally.definition.role != AllyRole.WhiteMage || ally.OwnedSkills.Any(s => s != null && s.tag == SkillTag.TimeAcceleration))) return false;
            if (option.kind == ActiveUpgradeKind.Add && option.addedSkill.tag == SkillTag.Meteor && (ally.definition.role != AllyRole.Mage || ally.OwnedSkills.Any(s => s != null && s.tag == SkillTag.Meteor))) return false;
            if (option.kind == ActiveUpgradeKind.Add && option.addedSkill.tag == SkillTag.ManaBolt && ((ally.definition.role != AllyRole.Mage && ally.definition.role != AllyRole.WhiteMage) || ally.OwnedSkills.Any(s => s != null && s.tag == SkillTag.ManaBolt))) return false;
            if (option.kind == ActiveUpgradeKind.Add && option.addedSkill.tag == SkillTag.Pierce && (ally.definition.role != AllyRole.Sharpshooter || ally.OwnedSkills.Any(s => s != null && s.tag == SkillTag.Pierce))) return false;
            if (option.kind != ActiveUpgradeKind.Add && (option.skillIndex < 0 || option.skillIndex >= ally.OwnedSkills.Count || ally.OwnedSkills[option.skillIndex] != option.original)) return false;
            if (option.kind == ActiveUpgradeKind.Enhance && (option.original.damage <= 0 || option.original.damageEnhanced)) return false;
            replacement = option.CreateSkill();
            bool applied = option.kind == ActiveUpgradeKind.Add ? ally.AddSkill(replacement) : ally.ReplaceSkill(option.skillIndex, replacement);
            if (!applied) return false;
            BeginNext(); return true;
        }
    }
}

