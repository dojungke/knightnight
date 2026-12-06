using System.Collections.Generic;
using System.Linq;

namespace TurnBattle
{
    // Builds read-only card text from the skill data and the owner's current effects.
    public static class SkillTooltipContent
    {
        public static string Description(SkillCard card)
        {
            if (card == null || card.skill == null) return "";
            var skill = card.ActingSkill;
            string text = string.IsNullOrWhiteSpace(skill.description)
                ? (card.EffectiveTargetMode == AllyTargetMode.AllEnemies ? "모든 적을 공격합니다." : "적 하나를 공격합니다.")
                : skill.description;
            if (skill.tag == SkillTag.Snipe && card.owner.HasPassive(PassiveId.Precision)) text += "\n마무리: 체력 절반 이하인 적에게 피해 +5";
            if (skill.tag == SkillTag.Burst && card.owner.HasPassive(PassiveId.RapidFire)) { text = text.Replace("무작위 대상에게 1회 추가로 발동한다.", "무작위 대상에게 2회 추가로 발동한다."); text += "\n3연사: 총 3번 발동"; }
            if (skill.tag == SkillTag.DaggerThrow && card.owner.HasPassive(PassiveId.TwinDaggers)) text += "\n쌍단검: 같은 대상에게 2회 공격";
            if (skill.tag == SkillTag.DaggerThrow && card.owner.HasPassive(PassiveId.DeepWound)) text += "\n깊은 상처: 출혈 중인 적에게 피해 +3";
            if (skill.tag == SkillTag.Clash && card.owner.HasPassive(PassiveId.Guardian)) text += "\n수호자: 모든 공격 기술에 추가 피해를 주고 단일 공격의 대상을 자신으로 바꿉니다.";
            if (skill.kind == AllySkillKind.SwordSlash && card.owner.HasEnchantment(AllyEnchantment.Fire)) text += "\n불 부여: 화상 3";
            if (skill.kind == AllySkillKind.SwordSlash && card.owner.HasEnchantment(AllyEnchantment.Lightning)) text += "\n전기 부여: 대상의 모든 스킬 슬롯에 배기 피해";
            if (card.IsEnchantment && card.ForEnemyTarget() != card) text += "\n적에게 사용하면 배기로 발동합니다.";
            if (card.skill.name == "회복마법" && card.skill.kind == AllySkillKind.AllyHeal && card.ForEnemyTarget() != card) text += "\n적에게 사용하면 지팡이 치기로 발동합니다.";
            if (card.IsManaFallback) text = card.CanResolve ? "마나가 부족해 " + card.skill.name + " 대신 " + skill.name + "가 발동합니다.\n" + text : "마나와 대체 스킬이 없어 사용할 수 없습니다.\n" + text;
            return text;
        }
        public static IReadOnlyList<StatusKind> RelatedStatuses(SkillCard card)
        {
            var statusKinds = new List<StatusKind>();
            if (card == null || card.skill == null || card.owner == null) return statusKinds;
            var actingSkill = card.ActingSkill;
            void AddStatus(StatusKind kind) { if (!statusKinds.Contains(kind)) statusKinds.Add(kind); }
            if (actingSkill.kind == AllySkillKind.EnchantFire) { AddStatus(StatusKind.EnchantFire); AddStatus(StatusKind.Strength); }
            if (actingSkill.kind == AllySkillKind.EnchantWater) AddStatus(StatusKind.EnchantWater);
            if (actingSkill.kind == AllySkillKind.EnchantLightning) AddStatus(StatusKind.EnchantLightning);
            if (actingSkill.kind == AllySkillKind.SwordSlash)
            {
                if (card.owner.HasEnchantment(AllyEnchantment.Fire)) AddStatus(StatusKind.EnchantFire);
                if (card.owner.HasEnchantment(AllyEnchantment.Water)) AddStatus(StatusKind.EnchantWater);
                if (card.owner.HasEnchantment(AllyEnchantment.Lightning)) AddStatus(StatusKind.EnchantLightning);
            }
            var resolved = card.ResolvedSkill();
            if (resolved.statusApplications != null)
                foreach (var status in resolved.statusApplications) if (status != null && status.amount > 0) AddStatus(status.kind);
            if (actingSkill.relatedStatuses != null)
                foreach (var status in actingSkill.relatedStatuses) if (status != null) AddStatus(status.kind);
            if (card.skill.manaCost > 0 || actingSkill.manaGain > 0) AddStatus(StatusKind.Mana);
            if (actingSkill.name == "회복마법" && card.owner.HasPassive(PassiveId.Empower)) AddStatus(StatusKind.Strength);
            if (!card.TargetsAlly && card.owner.HasPassive(PassiveId.SharpBlade) && (card.EffectiveDamage > 0 || actingSkill.additionalAreaDamage > 0 || actingSkill.damageToAllTargetActions > 0)) AddStatus(StatusKind.Bleed);
            var shownSkills = new HashSet<SkillTag>();
            if (actingSkill.relatedSkills != null)
                foreach (var reference in actingSkill.relatedSkills)
                {
                    if (reference == null || reference.tag == SkillTag.None || !shownSkills.Add(reference.tag)) continue;
                    foreach (var related in card.owner.OwnedSkills.Where(s => s != null && s.tag == reference.tag))
                    {
                        if (related.statusApplications != null)
                            foreach (var status in related.statusApplications) if (status != null && status.amount > 0) AddStatus(status.kind);
                        bool firePersists = actingSkill.kind == AllySkillKind.EnchantFire ||
                            (actingSkill.kind == AllySkillKind.EnchantWater && card.owner.RetainsEnchantmentAfterApplying(AllyEnchantment.Fire, AllyEnchantment.Water)) ||
                            (actingSkill.kind == AllySkillKind.EnchantLightning && card.owner.RetainsEnchantmentAfterApplying(AllyEnchantment.Fire, AllyEnchantment.Lightning));
                        if (related.kind == AllySkillKind.SwordSlash && firePersists) AddStatus(StatusKind.Burn);
                    }
                }
            return statusKinds;
        }
    }
}
