using System;
using System.Collections.Generic;

namespace TurnBattle
{
    // Computes the deterministic part of one hit without changing live battle state.
    // Random follow-up hits are evaluated only when they actually resolve.
    public sealed class BattleAttackForecast
    {
        readonly Dictionary<EnemyState, int> enemyHealth = new Dictionary<EnemyState, int>();
        readonly Dictionary<EnemyAction, int> actionHealth = new Dictionary<EnemyAction, int>();
        readonly IList<EnemyState> enemies;
        readonly SkillDefinition skill;
        readonly int coverDamage;

        BattleAttackForecast(IList<EnemyState> enemies, SkillDefinition skill, int coverDamage)
        {
            this.enemies = enemies; this.skill = skill; this.coverDamage = Math.Max(0, coverDamage);
            foreach (var enemy in enemies)
            {
                enemyHealth[enemy] = enemy.Health;
                foreach (var action in enemy.actions) actionHealth[action] = action.Health;
            }
        }
        public static BattleAttackForecast Calculate(IList<EnemyState> enemies, SkillDefinition skill, EnemyState target, EnemyAction action, AllyState owner = null, bool includeRepeatedHits = false, int coverDamage = 0)
        {
            var result = new BattleAttackForecast(enemies, skill, coverDamage);
            int hits = includeRepeatedHits ? 1 + Math.Max(0, skill.additionalSameTargetHits) : 1;
            for (int i = 0; i < hits && result.RemainingHealth(target) > 0; i++)
                result.ApplyHit(target, action != null && result.RemainingHealth(action) > 0 ? action : null, owner);
            return result;
        }
        void ApplyHit(EnemyState target, EnemyAction action, AllyState owner)
        {
            int damage = Math.Max(0, skill.damage);
            int bonus = RemainingHealth(target) == Math.Max(1, target.definition.maxHealth) ? Math.Max(0, skill.bonusDamageAgainstFullHealth) : 0;
            if ((long)RemainingHealth(target) * 2 <= Math.Max(1, target.definition.maxHealth)) bonus += Math.Max(0, skill.bonusDamageAgainstHalfHealth);
            if (target.Statuses.Get(StatusKind.Bleed) > 0) bonus += Math.Max(0, skill.bonusDamageAgainstBleeding);
            damage += bonus;
            var beforeHit = skill.damageToActionsOfDamagedEnemies ? new Dictionary<EnemyState, int>(enemyHealth) : null;
            if (action == null) ApplyPrimaryBodyDamage(target, damage);
            else
            {
                ApplyActionDamage(target, action, skill.ActionDamageAgainst(action, owner) + bonus, damage);
                if (skill.damageBodyOnActionHit) DamageBody(target, damage);
            }

            int slotDamage = Math.Max(0, skill.damageToAllTargetActions);
            if (slotDamage > 0)
            {
                var targets = new List<EnemyState> { target };
                if (beforeHit != null) foreach (var foe in enemies) if (foe != target && RemainingHealth(foe) < beforeHit[foe]) targets.Add(foe);
                foreach (var foe in targets)
                {
                    foreach (var slot in foe.actions)
                    {
                        if (RemainingHealth(foe) <= 0) break;
                        if (RemainingHealth(slot) > 0) ApplyActionDamage(foe, slot, slotDamage, damage);
                    }
                }
            }
            int splash = Math.Max(0, skill.additionalAreaDamage);
            if (splash > 0) foreach (var enemy in enemies) DamageBody(enemy, splash);
        }
        void ApplyActionDamage(EnemyState owner, EnemyAction action, int amount, int breakDamage)
        {
            if (RemainingHealth(owner) <= 0 || RemainingHealth(action) <= 0) return;
            actionHealth[action] = Math.Max(0, RemainingHealth(action) - amount);
            if (RemainingHealth(action) == 0)
            {
                ApplyPrimaryBodyDamage(owner, breakDamage);
                DamageBody(owner, Math.Max(0, skill.bodyDamageOnActionBreak));
                DamageBody(owner, coverDamage);
            }
        }
        void ApplyPrimaryBodyDamage(EnemyState target, int amount)
        {
            if (skill.targetMode == AllyTargetMode.AllEnemies)
                foreach (var enemy in enemies) DamageBody(enemy, amount);
            else DamageBody(target, amount);
        }
        void DamageBody(EnemyState enemy, int amount)
        {
            if (RemainingHealth(enemy) <= 0 || amount <= 0) return;
            foreach (var guard in enemy.actions)
                if (guard.definition.isDefense && RemainingHealth(guard) > 0)
                {
                    actionHealth[guard] = Math.Max(0, RemainingHealth(guard) - amount);
                    if (RemainingHealth(guard) == 0)
                    {
                        DamageBody(enemy, amount);
                        DamageBody(enemy, Math.Max(0, skill.bodyDamageOnActionBreak));
                        DamageBody(enemy, coverDamage);
                    }
                    return;
                }
            enemyHealth[enemy] = Math.Max(0, RemainingHealth(enemy) - amount);
        }
        public int RemainingHealth(EnemyState enemy) => enemyHealth.TryGetValue(enemy, out int value) ? value : enemy.Health;
        public int RemainingHealth(EnemyAction action) => actionHealth.TryGetValue(action, out int value) ? value : action.Health;
    }
}
