using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnBattle
{
    public enum EquipmentSlot { Weapon, Armor }
    [Serializable] public sealed class EquipmentDefinition
    {
        public string name;
        public EquipmentSlot slot;
        public int attackBonus, healthBonus;
        public Sprite icon;
        public string Effect => slot == EquipmentSlot.Weapon ? "피해 +" + attackBonus : "최대 체력 +" + healthBonus;
    }
    public static class EquipmentCatalog
    {
        public static readonly EquipmentDefinition[] Items = {
            new EquipmentDefinition { name = "목검", slot = EquipmentSlot.Weapon, attackBonus = 1 },
            new EquipmentDefinition { name = "철검", slot = EquipmentSlot.Weapon, attackBonus = 2 },
            new EquipmentDefinition { name = "천 갑옷", slot = EquipmentSlot.Armor, healthBonus = 10 },
            new EquipmentDefinition { name = "가죽 갑옷", slot = EquipmentSlot.Armor, healthBonus = 20 }
        };
    }
    public enum AllyTargetMode { Single, AllEnemies }
    public enum AllySkillKind { Damage, SwordSlash, EnchantFire, EnchantWater, AllyDraw, AllyHeal, EnchantLightning, TimeAcceleration }
    [Flags] public enum AllyEnchantment { None = 0, Fire = 1, Water = 2, Lightning = 4 }
    [Serializable] public sealed class SkillReference { public SkillTag tag; }
    [Serializable] public sealed class StatusReference { public StatusKind kind; }
    [Serializable] public class SkillDefinition
    {
        public SkillDefinition Copy() => (SkillDefinition)MemberwiseClone();
        public string name = "Strike";
        [TextArea(2, 5)] public string description;
        [Min(0)] public int damage = 5;
        public bool damageEnhanced;
        public AllySkillKind kind = AllySkillKind.Damage;
        [Min(0)] public int supportValue;
        [Min(0)] public int manaCost;
        [Min(0)] public int manaGain;
        public SkillTag fallbackSkillTag;
        public SkillTag tag;
        [Tooltip("Extra damage applied only when hitting an enemy action.")]
        [Min(0)] public int bonusActionDamage;
        [Tooltip("Extra damage against an action that targets this card owner.")]
        [Min(0)] public int bonusAgainstOwnTargetingActions;
        [Tooltip("Add a copy to hand when this card breaks an enemy action.")]
        public bool gainCopyOnActionBreak;
        [Min(0)] public int bodyDamageOnActionBreak;
        [Tooltip("Add a copy to hand if this attack breaks an action or defeats an enemy.")]
        public bool gainCopyOnActionBreakOrKill;
        [Tooltip("After the chosen target, repeat against a random living enemy body or prepared action.")]
        [Min(0)] public int additionalRandomHits;
        [Min(0)] public int additionalSameTargetHits;
        [Tooltip("Repeat against random enemies and prepared actions while mana remains, spending one mana per repeat.")]
        public bool repeatRandomWhileMana;
        [Tooltip("Extra damage to each surviving prepared action of the selected enemy.")]
        [Min(0)] public int damageToAllTargetActions;
        public bool damageToActionsOfDamagedEnemies;
        public bool damageBodyOnActionHit;
        [Min(0)] public int bonusDamageAgainstFullHealth;
        [Min(0)] public int bonusDamageAgainstHalfHealth;
        [Min(0)] public int bonusDamageAgainstBleeding;
        [Tooltip("Extra damage to every living enemy body after the primary hit.")]
        [Min(0)] public int additionalAreaDamage;
        public List<StatusApplication> statusApplications = new List<StatusApplication>();
        public List<SkillReference> relatedSkills = new List<SkillReference>();
        public List<StatusReference> relatedStatuses = new List<StatusReference>();
        public int DamageAgainstAction => Math.Max(0, damage) + Math.Max(0, bonusActionDamage);
        public int ActionDamageAgainst(EnemyAction action, AllyState owner) => DamageAgainstAction + (action != null && (action.Targets(owner) || (tag == SkillTag.Clash && owner != null && owner.HasPassive(PassiveId.Guardian) && action.Health > 0)) ? Math.Max(0, bonusAgainstOwnTargetingActions) : 0);
        public AllyTargetMode targetMode = AllyTargetMode.Single;
        public Sprite icon;
    }
    [Serializable] public class AllyDefinition
    {
        public string name = "Ally";
        public AllyRole role;
        [Min(1)] public int maxHealth = 30;
        [Min(1)] public int level = 1;
        [Min(0)] public int experience;
        public List<string> passives = new List<string>();
        public Sprite portrait;
        public Sprite prepareSprite;
        public Sprite attackSprite;
        public bool useIseinParts;
        [Tooltip("Optional world-space character prefab. Used instead of the portrait placeholder.")] public GameObject battlePrefab;
        public List<SkillDefinition> skills = new List<SkillDefinition>();
    }
    public enum EnemyTargetMode { Single, AllAllies }
    [Serializable] public class EnemySkillDefinition
    {
        public string name = "Attack";
        [TextArea(2, 5)] public string description;
        [Tooltip("Initial health. Its remaining value is also the damage dealt when this action executes.")]
        [Min(1)] public int health = 6;
        public EnemyTargetMode targetMode = EnemyTargetMode.Single;
        public bool isDefense;
        [Min(0)] public int bleedAmount;
        public bool burnEqualToDamage;
        public Sprite icon;
    }
    [Serializable] public class EnemyActionRule
    {
        [Tooltip("Rule is active when current HP / max HP is at or below this value.")]
        [Range(0, 1)] public float maximumHealthRatio = 1;
        [Min(1)] public int firstTurn = 1;
        [Min(1)] public int everyTurns = 1;
        [Min(0)] public int count = 1;
        public EnemySkillDefinition skill = new EnemySkillDefinition();
        public bool Matches(int turn, int health, int maxHealth) => turn >= firstTurn && (turn - firstTurn) % Math.Max(1, everyTurns) == 0 && (float)health / maxHealth <= maximumHealthRatio;
    }
    [Serializable] public class EnemyDefinition
    {
        public string name = "Enemy";
        [TextArea(2, 5)] public string description;
        [Min(1)] public int maxHealth = 35;
        public Sprite portrait;
        [Tooltip("Optional world-space character prefab. Used instead of the portrait placeholder.")] public GameObject battlePrefab;
        public List<EnemyActionRule> rules = new List<EnemyActionRule>();
    }
    [CreateAssetMenu(menuName = "Turn Battle/Encounter")]
    public class BattleConfig : ScriptableObject
    {
        public static AllyDefinition CreateSharpshooter()
        {
            var ally = new AllyDefinition { name = "저격수", role = AllyRole.Sharpshooter, maxHealth = 30 };
            ally.skills.Add(new SkillDefinition { name = "저격", tag = SkillTag.Snipe, description = "15의 피해를 가한다.", damage = 15 });
            for (int i = 0; i < 2; i++)
            {
                var burst = new SkillDefinition { name = "난사", tag = SkillTag.Burst, description = "6의 피해를 가하고 출혈 1을 부여한다. 무작위 대상에게 1회 추가로 발동한다.", damage = 6, additionalRandomHits = 1 };
                burst.statusApplications.Add(new StatusApplication { kind = StatusKind.Bleed, target = StatusApplicationTarget.SelectedEnemy, amount = 1 });
                ally.skills.Add(burst);
            }
            for (int i = 0; i < 3; i++) ally.skills.Add(new SkillDefinition { name = "견제", tag = SkillTag.Suppress, description = "5의 피해를 가한다. 대상이 스킬이면 추가로 3의 피해를 가한다.", damage = 5, bonusActionDamage = 3 });
            return ally;
        }
        public static AllyDefinition CreateIsein()
        {
            var ally = CreateSharpshooter();
            ally.name = "이세인";
            ally.useIseinParts = true;
            return ally;
        }
        public static AllyDefinition CreateMage()
        {
            var ally = new AllyDefinition { name = "마법사", role = AllyRole.Mage, maxHealth = 30 };
            ally.skills.Add(new SkillDefinition { name = "전격", tag = SkillTag.Lightning, description = "마나 1을 소모한다. 7의 피해를 준다. 추가로 해당 적의 모든 스킬 슬롯에 7의 피해를 가한다.", damage = 7, damageToAllTargetActions = 7, manaCost = 1, fallbackSkillTag = SkillTag.Staff });
            for (int i = 0; i < 2; i++)
            {
                var fireball = new SkillDefinition { name = "화염구", tag = SkillTag.Fireball, description = "마나 1을 소모한다. 5의 피해를 준다. 추가로 5의 광역 피해를 가하고 모든 적에게 화상 6을 부여한다.", damage = 5, additionalAreaDamage = 5, manaCost = 1, fallbackSkillTag = SkillTag.Staff };
                fireball.statusApplications.Add(new StatusApplication { kind = StatusKind.Burn, target = StatusApplicationTarget.AllEnemies, amount = 6 });
                ally.skills.Add(fireball);
            }
            for (int i = 0; i < 3; i++) ally.skills.Add(new SkillDefinition { name = "지팡이 치기", tag = SkillTag.Staff, description = "5의 피해를 주고 마나 1을 얻는다.", damage = 5, manaGain = 1 });
            return ally;
        }
        public static AllyDefinition CreateSpellblade()
        {
            var ally = new AllyDefinition { name = "마검사", role = AllyRole.Spellblade, maxHealth = 30 };
            for (int j = 0; j < 2; j++)
            {
                var fire = new SkillDefinition { name = "마법 부여(불)", description = "불 부여가 유지되는 동안 힘 2를 얻고 배기에 화상 3을 부여한다. 적에게 사용하면 배기로 발동한다.", damage = 0, kind = AllySkillKind.EnchantFire };
                fire.relatedSkills.Add(new SkillReference { tag = SkillTag.Slash }); fire.relatedStatuses.Add(new StatusReference { kind = StatusKind.Burn }); fire.relatedStatuses.Add(new StatusReference { kind = StatusKind.Strength }); ally.skills.Add(fire);
            }
            for (int j = 0; j < 2; j++)
            {
                var water = new SkillDefinition { name = "마법 부여(물)", description = "배기 스킬이 광역 피해를 가한다. 적에게 사용하면 배기로 발동한다.", damage = 0, kind = AllySkillKind.EnchantWater };
                water.relatedSkills.Add(new SkillReference { tag = SkillTag.Slash }); ally.skills.Add(water);
            }
            for (int j = 0; j < 2; j++) ally.skills.Add(new SkillDefinition { name = "배기", tag = SkillTag.Slash, description = "적에게 6의 피해를 가한다.", damage = 6, kind = AllySkillKind.SwordSlash });
            return ally;
        }
        public static SkillDefinition CreateLightningEnchantment()
        {
            var skill = new SkillDefinition { name = "마법 부여(전기)", description = "전기 부여 중 배기에 맞은 적의 모든 스킬 슬롯에 배기 피해를 추가로 가한다. 적에게 사용하면 배기로 발동한다.", damage = 0, kind = AllySkillKind.EnchantLightning };
            skill.relatedSkills.Add(new SkillReference { tag = SkillTag.Slash });
            skill.relatedStatuses.Add(new StatusReference { kind = StatusKind.EnchantLightning });
            return skill;
        }
        public static SkillDefinition CreatePierce() => new SkillDefinition { name = "관통", tag = SkillTag.Pierce, damage = 8, damageBodyOnActionHit = true, description = "8의 피해를 준다. 적 스킬에 사용하면 같은 피해를 본체에 추가로 가한다." };

        public static SkillDefinition CreateTimeAcceleration() => new SkillDefinition { name = "시간 가속", tag = SkillTag.TimeAcceleration, kind = AllySkillKind.TimeAcceleration, damage = 0, description = "적의 턴을 건너뛰고 아군의 턴을 다시 시작한다. 전투마다 1회 사용 가능." };
        public static SkillDefinition CreateMeteor()
        {
            var skill = new SkillDefinition { name = "메테오", tag = SkillTag.Meteor, damage = 20, manaCost = 3, fallbackSkillTag = SkillTag.Staff, targetMode = AllyTargetMode.AllEnemies, description = "마나 3을 소모한다. 모든 적에게 피해 20을 주고 화상 10을 부여한다." };
            skill.statusApplications.Add(new StatusApplication { kind = StatusKind.Burn, target = StatusApplicationTarget.AllEnemies, amount = 10 });
            return skill;
        }
        public static SkillDefinition CreateManaBolt()
        {
            var skill = new SkillDefinition { name = "마탄", tag = SkillTag.ManaBolt, damage = 8, repeatRandomWhileMana = true, description = "적에게 8의 피해를 가한다. 마나가 있으면 1씩 소모하며 무작위 대상에게 다시 사용한다." };
            skill.relatedStatuses.Add(new StatusReference { kind = StatusKind.Mana });
            return skill;
        }
        public static AllyDefinition CreateKnight()
        {
            var ally = new AllyDefinition { name = "기사", role = AllyRole.Knight, maxHealth = 30 };
            var strike = new SkillDefinition { name = "기사의 일격", tag = SkillTag.KnightStrike, description = "10의 피해를 가한다. 적 기술을 파괴하면 해당 적 본체에 추가 피해 5를 가한다.", damage = 10, bodyDamageOnActionBreak = 5 };
            strike.relatedSkills.Add(new SkillReference { tag = SkillTag.KnightStrike }); ally.skills.Add(strike);
            for (int i = 0; i < 2; i++) ally.skills.Add(new SkillDefinition { name = "격돌", tag = SkillTag.Clash, description = "7의 피해를 가한다. 자신을 대상으로 하는 스킬에 사용 시 추가로 7의 피해를 가한다.", damage = 7, bonusAgainstOwnTargetingActions = 7 });
            for (int i = 0; i < 3; i++) ally.skills.Add(new SkillDefinition { name = "배기", tag = SkillTag.Slash, description = "적에게 6의 피해를 가한다.", damage = 6 });
            return ally;
        }
        public static AllyDefinition CreateWhiteMage()
        {
            var ally = new AllyDefinition { name = "백마법사", role = AllyRole.WhiteMage, maxHealth = 30 };
            ally.skills.Add(new SkillDefinition { name = "가속마법", description = "마나 1을 소모한다. 아군의 스킬을 무작위로 2장 뽑는다.", damage = 0, kind = AllySkillKind.AllyDraw, supportValue = 2, manaCost = 1, fallbackSkillTag = SkillTag.Staff });
            for (int i = 0; i < 2; i++) ally.skills.Add(new SkillDefinition { name = "회복마법", description = "마나 1을 소모한다. 아군의 체력을 6 회복한다.", damage = 0, kind = AllySkillKind.AllyHeal, supportValue = 6, manaCost = 1, fallbackSkillTag = SkillTag.Staff });
            for (int i = 0; i < 3; i++) ally.skills.Add(new SkillDefinition { name = "지팡이 치기", tag = SkillTag.Staff, description = "5의 피해를 주고 마나 1을 얻는다.", damage = 5, manaGain = 1 });
            return ally;
        }
        public static AllyDefinition CreateRogue()
        {
            var a = new AllyDefinition { name = "도적", role = AllyRole.Rogue, maxHealth = 30 };
            var stab = new SkillDefinition { name = "급소 찌르기", tag = SkillTag.VitalStab, damage = 10, description = "10의 피해를 가하고 출혈 2를 부여한다." };
            stab.statusApplications.Add(new StatusApplication { kind = StatusKind.Bleed, target = StatusApplicationTarget.SelectedEnemy, amount = 2 }); a.skills.Add(stab);
            for (int i = 0; i < 2; i++) a.skills.Add(new SkillDefinition { name = "기습", tag = SkillTag.Ambush, damage = 8, bonusDamageAgainstFullHealth = 6, description = "8의 피해를 가한다. 본체 체력이 가득 찬 적에게 6의 추가 피해를 가한다." });
            for (int i = 0; i < 3; i++) a.skills.Add(new SkillDefinition { name = "단검 투척", tag = SkillTag.DaggerThrow, damage = 6, description = "6의 피해를 가한다." });
            return a;
        }
        public static AllyDefinition CreateBreaker()
        {
            var a = new AllyDefinition { name = "파괴자", role = AllyRole.Breaker, maxHealth = 30 };
            a.skills.Add(new SkillDefinition { name = "분쇄", tag = SkillTag.Crush, damage = 8, bonusActionDamage = 3, description = "8의 피해를 가한다. 적 스킬에는 피해가 3 증가한다." });
            for (int i = 0; i < 2; i++) a.skills.Add(new SkillDefinition { name = "균열", tag = SkillTag.Fracture, damage = 4, bonusActionDamage = 2, description = "4의 피해를 가한다. 적 스킬에는 피해가 2 증가한다." });
            for (int i = 0; i < 3; i++) a.skills.Add(new SkillDefinition { name = "타격", damage = 5, description = "5의 피해를 가한다." });
            return a;
        }
        public static AllyDefinition CreateTactician()
        {
            var a = new AllyDefinition { name = "전술가", role = AllyRole.Tactician, maxHealth = 30 };
            a.skills.Add(new SkillDefinition { name = "지휘", kind = AllySkillKind.AllyDraw, damage = 0, supportValue = 2, description = "선택한 아군의 스킬을 2장 뽑는다." });
            for (int i = 0; i < 2; i++) a.skills.Add(new SkillDefinition { name = "응급 처치", tag = SkillTag.FieldAid, kind = AllySkillKind.AllyHeal, damage = 0, supportValue = 4, description = "아군의 체력을 4 회복한다." });
            for (int i = 0; i < 3; i++) a.skills.Add(new SkillDefinition { name = "견제 사격", tag = SkillTag.TacticShot, damage = 4, bonusActionDamage = 1, description = "4의 피해를 가한다. 적 스킬에는 피해가 1 증가한다." });
            return a;
        }
        public List<AllyDefinition> allies = new List<AllyDefinition>();
        public List<EnemyDefinition> enemies = new List<EnemyDefinition>();
    }
}






