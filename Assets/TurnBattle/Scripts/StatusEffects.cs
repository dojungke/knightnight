using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TurnBattle
{
    public enum StatusKind { Burn, Bleed, Mana, EnchantFire, EnchantWater, EnchantLightning, Strength }
    public static class StatusDescriptions
    {
        public static bool IsEnchantment(StatusKind kind) => kind == StatusKind.EnchantFire || kind == StatusKind.EnchantWater || kind == StatusKind.EnchantLightning;
        public static string Name(StatusKind kind)
        {
            switch (kind) { case StatusKind.Strength: return "힘"; case StatusKind.Burn: return "화상"; case StatusKind.Bleed: return "출혈"; case StatusKind.Mana: return "마나"; case StatusKind.EnchantFire: return "마법 부여(불)"; case StatusKind.EnchantWater: return "마법 부여(물)"; case StatusKind.EnchantLightning: return "마법 부여(전기)"; default: return kind.ToString(); }
        }
        public static string Description(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Strength: return "수치만큼 공격 기술의 피해가 증가합니다. 전투가 끝나면 사라지며, 불 부여로 얻은 힘은 불 부여가 끝나면 사라집니다.";
                case StatusKind.Burn: return "수치만큼 피해를 받고 수치가 절반으로 줄어듭니다. 소수점은 버립니다.";
                case StatusKind.Bleed: return "각 출혈은 따로 적용됩니다. 각각 체력 피해 5를 주고 수치가 1 감소합니다.";
                case StatusKind.Mana: return "일부 마법에 사용합니다. 부족하면 지팡이 치기로 발동하며 마나 1을 얻습니다.";
                case StatusKind.EnchantFire: return "배기에 화상 3을 부여하고, 불 부여가 유지되는 동안 힘 2를 얻습니다.";
                case StatusKind.EnchantWater: return "배기가 모든 적에게 피해를 줍니다.";
                case StatusKind.EnchantLightning: return "배기에 맞은 적의 모든 스킬 슬롯에 배기 피해를 추가로 줍니다.";
                default: return "설명이 없습니다.";
            }
        }
    }
    public enum StatusApplicationTarget { SelectedEnemy, AllEnemies, SelectedAndDamagedEnemies }
    [Serializable] public sealed class StatusApplication
    {
        public StatusKind kind;
        public StatusApplicationTarget target;
        [Min(0)] public int amount;
    }
    public interface IStatusRule
    {
        bool Independent { get; }
        // Returns the remaining stacks after resolving the effect.
        int ResolveEndOfTurn(int stacks, Action<int> takeDamage);
    }
    public sealed class BurnStatusRule : IStatusRule
    {
        public bool Independent => false;
        public int ResolveEndOfTurn(int stacks, Action<int> takeDamage)
        {
            takeDamage(stacks);
            return stacks / 2;
        }
    }
    public sealed class BleedStatusRule : IStatusRule
    {
        public bool Independent => true;
        public int ResolveEndOfTurn(int stacks, Action<int> takeDamage)
        {
            takeDamage(5);
            return stacks - 1;
        }
    }
    public sealed class ManaStatusRule : IStatusRule
    {
        public bool Independent => false;
        public int ResolveEndOfTurn(int stacks, Action<int> takeDamage) => stacks;
    }
    public sealed class EnchantmentStatusRule : IStatusRule
    {
        public bool Independent => false;
        public int ResolveEndOfTurn(int stacks, Action<int> takeDamage) => stacks;
    }
    public sealed class StatusCollection
    {
        static readonly Dictionary<StatusKind, IStatusRule> rules = new Dictionary<StatusKind, IStatusRule>
        {
            { StatusKind.Burn, new BurnStatusRule() },
            { StatusKind.Bleed, new BleedStatusRule() },
            { StatusKind.Mana, new ManaStatusRule() },
            { StatusKind.EnchantFire, new EnchantmentStatusRule() },
            { StatusKind.EnchantWater, new EnchantmentStatusRule() },
            { StatusKind.EnchantLightning, new EnchantmentStatusRule() },
            { StatusKind.Strength, new ManaStatusRule() }
        };
        readonly Dictionary<StatusKind, int> stacks = new Dictionary<StatusKind, int>();
        readonly Dictionary<StatusKind, List<int>> independentStacks = new Dictionary<StatusKind, List<int>>();
        public IEnumerable<KeyValuePair<StatusKind, int>> Entries => stacks;
        public IEnumerable<KeyValuePair<StatusKind, int>> DisplayEntries
        {
            get
            {
                foreach (var entry in stacks)
                {
                    if (independentStacks.TryGetValue(entry.Key, out var instances))
                    {
                        foreach (int value in instances) yield return new KeyValuePair<StatusKind, int>(entry.Key, value);
                    }
                    else yield return entry;
                }
            }
        }
        public int Get(StatusKind kind) => stacks.TryGetValue(kind, out int value) ? value : 0;
        public void Remove(StatusKind kind) { stacks.Remove(kind); independentStacks.Remove(kind); }
        public bool TrySpend(StatusKind kind, int amount)
        {
            if (amount <= 0) return true;
            if (!rules.TryGetValue(kind, out var rule) || rule.Independent || Get(kind) < amount) return false;
            int remaining = Get(kind) - amount;
            if (remaining == 0) stacks.Remove(kind); else stacks[kind] = remaining;
            return true;
        }
        public void Add(StatusKind kind, int amount)
        {
            if (amount <= 0 || !rules.TryGetValue(kind, out var rule)) return;
            if (rule.Independent)
            {
                if (!independentStacks.TryGetValue(kind, out var instances))
                    independentStacks[kind] = instances = new List<int>();
                instances.Add(amount);
            }
            stacks[kind] = (int)Math.Min(int.MaxValue, (long)Get(kind) + amount);
        }
        public void Clear() { stacks.Clear(); independentStacks.Clear(); }
        public void ResolveEndOfTurn(Action<int> takeDamage, Func<bool> isAlive)
        {
            foreach (var entry in stacks.ToArray())
            {
                if (!isAlive()) { Clear(); break; }
                if (!rules.TryGetValue(entry.Key, out var rule)) continue;
                if (rule.Independent)
                {
                    if (!independentStacks.TryGetValue(entry.Key, out var instances)) continue;
                    var remainingInstances = new List<int>();
                    long total = 0;
                    foreach (int instance in instances.ToArray())
                    {
                        int remainingInstance = rule.ResolveEndOfTurn(instance, takeDamage);
                        if (!isAlive()) break;
                        if (remainingInstance > 0) { remainingInstances.Add(remainingInstance); total += remainingInstance; }
                    }
                    if (!isAlive()) { Clear(); break; }
                    if (remainingInstances.Count == 0) { independentStacks.Remove(entry.Key); stacks.Remove(entry.Key); }
                    else { independentStacks[entry.Key] = remainingInstances; stacks[entry.Key] = (int)Math.Min(int.MaxValue, total); }
                    continue;
                }
                int remaining = rule.ResolveEndOfTurn(entry.Value, takeDamage);
                if (!isAlive()) { Clear(); break; }
                if (remaining <= 0) stacks.Remove(entry.Key); else stacks[entry.Key] = remaining;
            }
        }
    }
}
