using System;
using System.Collections.Generic;
using System.Linq;

namespace TurnBattle
{
    public enum TileKind { Battle, Event, Rest, Recruit, Boss, Shop, Elite }
    public enum RunStage { Map, Battle, Rest, Event, Recruit, EventDraft, Won, Lost, Shop }
    public enum EventKind { Supplies, Training, Encounter }
    public sealed class MapTile
    {
        public readonly int row, column;
        public readonly TileKind kind;
        public MapTile(int row, int column, TileKind kind) { this.row = row; this.column = column; this.kind = kind; }
    }
    public sealed class RunState
    {
        public const int Rows = 8;
        public const int ChapterCount = 1;
        public const int MaxPartySize = 3;
        public EquipmentDefinition BattleDrop { get; private set; }
        bool battleDropResolved, battleDropEquipped;
        public int Chapter { get; private set; } = 1;
        readonly BattleConfig config;
        readonly IRandomSource random;
        readonly List<AllyState> party = new List<AllyState>();
        readonly List<MapTile> tiles = new List<MapTile>();
        readonly List<MapTile> visited = new List<MapTile>();
        readonly List<EquipmentDefinition> inventory = new List<EquipmentDefinition>();
        public IReadOnlyList<EquipmentDefinition> Inventory => inventory;
        readonly PassiveDraft eventDraft;
        public IReadOnlyList<AllyState> Party => party;
        public IReadOnlyList<MapTile> Tiles => tiles;
        public AllyState Captain => party[0];
        public RunStage Stage { get; private set; } = RunStage.Map;
        public EventKind CurrentEvent { get; private set; }
        public AllyState Candidate { get; private set; }
        public int Row { get; private set; } = -1;
        public int Column { get; private set; } = -1;
        public MapTile CurrentTile { get; private set; }
        public bool WasVisited(MapTile tile) => visited.Contains(tile);
        public bool HasPath(MapTile from, MapTile to)
        {
            if (from == null || to == null || !tiles.Contains(from) || !tiles.Contains(to) || to.row != from.row + 1) return false;
            if (to.kind == TileKind.Boss) return true;
            if (from.column == to.column) return true;
            int branch = (from.row + Chapter) % 4;
            return branch == 0 ? from.column == 0 && to.column == 1 :
                   branch == 1 ? from.column == 2 && to.column == 1 :
                   branch == 2 ? from.column == 1 && to.column == 0 :
                                 from.column == 1 && to.column == 2;
        }
        public PassiveDraft EventDraft => eventDraft;
        public event Action Changed;
#if UNITY_EDITOR
        public IReadOnlyList<AllyDefinition> EditorAvailableAllies => config.allies;
        public bool EditorSetCaptain(AllyState ally)
        {
            if (Stage != RunStage.Map || ally == null || !party.Contains(ally)) return false;
            var previous = party[0];
            if (previous == ally) return true;
            previous.RemoveEditorPassive(PassiveId.Captain);
            int index = party.IndexOf(ally); party[index] = previous; party[0] = ally;
            ally.Learn(PassiveId.Captain); Changed?.Invoke(); return true;
        }
        public bool EditorAddPartyMember(AllyDefinition definition)
        {
            if (Stage != RunStage.Map || definition == null || !config.allies.Contains(definition) || party.Count >= MaxPartySize || party.Any(p => p.definition == definition)) return false;
            party.Add(MakeCandidate(definition, 1)); Changed?.Invoke(); return true;
        }
#endif
        public RunState(BattleConfig config, IRandomSource random)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (config.allies == null || config.allies.Count == 0) throw new ArgumentException("Run requires at least one character.");
            eventDraft = new PassiveDraft(random);
            var leader = MakeCandidate(config.allies[random.Range(config.allies.Count)], 1);
            leader.Learn(PassiveId.Captain); party.Add(leader);
            BuildMap();
            eventDraft.QueueInitialPassiveChoice(leader); eventDraft.BeginNext();
            if (eventDraft.IsChoosing) Stage = RunStage.EventDraft;
        }
        void BuildMap()
        {
            tiles.Clear(); visited.Clear(); Row = -1; Column = -1; CurrentTile = null;
            TileKind[,] pattern = {
                {TileKind.Battle, TileKind.Battle, TileKind.Recruit},
                {TileKind.Battle, TileKind.Battle, TileKind.Event},
                {TileKind.Battle, TileKind.Battle, TileKind.Event},
                {TileKind.Battle, TileKind.Elite, TileKind.Rest},
                {TileKind.Battle, TileKind.Battle, TileKind.Recruit},
                {TileKind.Battle, TileKind.Battle, TileKind.Event},
                {TileKind.Battle, TileKind.Elite, TileKind.Event},
                {TileKind.Battle, TileKind.Battle, TileKind.Rest}
            };
            for (int row = 0; row < Rows; row++)
            {
                var rowTypes = new List<TileKind>(); for (int i = 0; i < 3; i++) rowTypes.Add(pattern[row, i]);
                for (int col = 0; col < 3; col++) { int i = random.Range(rowTypes.Count); tiles.Add(new MapTile(row, col, rowTypes[i])); rowTypes.RemoveAt(i); }
            }
            tiles.Add(new MapTile(Rows, 1, TileKind.Boss));
        }
        AllyState MakeCandidate(AllyDefinition data, int count)
        {
            var ally = new AllyState(data, false); ally.SetRecruitLevel(count);
            return ally;
        }
        public bool CanSelect(MapTile tile)
        {
            if (Stage != RunStage.Map || tile == null || !tiles.Contains(tile) || tile.row != Row + 1) return false;
            return Row < 0 || HasPath(CurrentTile, tile);
        }
        public bool Select(MapTile tile)
        {
            if (!CanSelect(tile)) return false;
            Row = tile.row; Column = tile.column; CurrentTile = tile; visited.Add(tile); Candidate = null;
            switch (tile.kind)
            {
                case TileKind.Battle: case TileKind.Elite: case TileKind.Boss: battleDropResolved = false; battleDropEquipped = false; BattleDrop = null; Stage = RunStage.Battle; break;
                case TileKind.Rest: Stage = RunStage.Rest; break;
                case TileKind.Event: CurrentEvent = (EventKind)random.Range(3); Stage = RunStage.Event; break;
                case TileKind.Recruit: PrepareRecruit(); break;
            }
            Changed?.Invoke(); return true;
        }
        void PrepareRecruit()
        {
            var available = config.allies.Where(a => !party.Any(p => p.definition == a)).ToList();
            int count = Math.Min(5, Chapter + Math.Max(0, Row) / 2);
            Candidate = available.Count == 0 ? null : MakeCandidate(available[random.Range(available.Count)], count);
            Stage = RunStage.Recruit;
        }
        public bool EncounterRecruit() { if (Stage != RunStage.Event || CurrentEvent != EventKind.Encounter) return false; PrepareRecruit(); Changed?.Invoke(); return true; }
        public bool Recruit(int replaceIndex = -1)
        {
            if (Stage != RunStage.Recruit || Candidate == null || party.Any(p => p.definition == Candidate.definition)) return false;
            if (party.Count < MaxPartySize) party.Add(Candidate);
            else { if (replaceIndex <= 0 || replaceIndex >= party.Count) return false; var old = party[replaceIndex]; Candidate.SetEquipment(EquipmentSlot.Weapon, old.SetEquipment(EquipmentSlot.Weapon, null)); ReturnEquipment(old, EquipmentSlot.Armor); party[replaceIndex] = Candidate; }
            var recruited = Candidate; Candidate = null;
            eventDraft.QueueInitialPassiveChoice(recruited); eventDraft.BeginNext();
            Stage = eventDraft.IsChoosing ? RunStage.EventDraft : RunStage.Map; Changed?.Invoke(); return true;
        }
        void ReturnEquipment(AllyState ally, EquipmentSlot slot)
        {
            var item = ally.SetEquipment(slot, null); if (item != null) inventory.Add(item);
        }
        public bool SwapWeapons(AllyState first, AllyState second)
        {
            if ((Stage != RunStage.Map && Stage != RunStage.Battle) || first == null || second == null || first == second || !party.Contains(first) || !party.Contains(second) || (first.Weapon == null && second.Weapon == null)) return false;
            var firstWeapon = first.Weapon; var secondWeapon = second.Weapon;
            first.SetEquipment(EquipmentSlot.Weapon, secondWeapon); second.SetEquipment(EquipmentSlot.Weapon, firstWeapon);
            Changed?.Invoke(); return true;
        }
        public bool Equip(AllyState ally, int inventoryIndex)
        {
            if (Stage != RunStage.Map || ally == null || !party.Contains(ally) || inventoryIndex < 0 || inventoryIndex >= inventory.Count) return false;
            var item = inventory[inventoryIndex]; inventory.RemoveAt(inventoryIndex);
            var previous = ally.SetEquipment(item.slot, item); if (previous != null) inventory.Add(previous);
            Changed?.Invoke(); return true;
        }
        public bool EquipBattleDrop(AllyState ally)
        {
            if (Stage != RunStage.Battle || !battleDropResolved || battleDropEquipped || BattleDrop == null || ally == null || !party.Contains(ally)) return false;
            int index = inventory.LastIndexOf(BattleDrop);
            if (index < 0) return false;
            inventory.RemoveAt(index);
            battleDropEquipped = true;
            var previous = ally.SetEquipment(BattleDrop.slot, BattleDrop);
            if (previous != null) inventory.Add(previous);
            Changed?.Invoke(); return true;
        }
        public bool Unequip(AllyState ally, EquipmentSlot slot)
        {
            if (Stage != RunStage.Map || ally == null || !party.Contains(ally)) return false;
            if ((slot == EquipmentSlot.Weapon ? ally.Weapon : ally.Armor) == null) return false;
            ReturnEquipment(ally, slot); Changed?.Invoke(); return true;
        }
        public bool HealParty()
        {
            if (Stage != RunStage.Rest) return false;
            foreach (var ally in party) ally.Heal(Math.Max(1, ally.MaxHealth * 3 / 10));
            Stage = RunStage.Map; Changed?.Invoke(); return true;
        }
        public bool Revive(AllyState ally)
        {
            if (Stage != RunStage.Rest || ally == null || !party.Contains(ally) || ally.Alive) return false;
            ally.Revive(Math.Max(1, ally.MaxHealth * 3 / 10)); Stage = RunStage.Map; Changed?.Invoke(); return true;
        }
        public bool TakeSupplies()
        {
            if (Stage != RunStage.Event || CurrentEvent != EventKind.Supplies) return false;
            foreach (var ally in party) ally.Heal(Math.Max(1, ally.MaxHealth / 5));
            Stage = RunStage.Map; Changed?.Invoke(); return true;
        }
        public bool Train(AllyState ally)
        {
            if (Stage != RunStage.Event || CurrentEvent != EventKind.Training || ally == null || !party.Contains(ally) || !ally.Alive) return false;
            eventDraft.GrantExperience(ally, 2); eventDraft.BeginNext(); Stage = eventDraft.IsChoosing ? RunStage.EventDraft : RunStage.Map;
            Changed?.Invoke(); return true;
        }
        public bool ChooseEventPassive(PassiveId id)
        {
            if (Stage != RunStage.EventDraft || !eventDraft.Choose(id)) return false;
            if (!eventDraft.IsChoosing) Stage = RunStage.Map;
            Changed?.Invoke(); return true;
        }
        public bool ChooseEventActiveUpgrade(int index)
        {
            if (Stage != RunStage.EventDraft || !eventDraft.ChooseActive(index, out _, out _, out _)) return false;
            if (!eventDraft.IsChoosing) Stage = RunStage.Map;
            Changed?.Invoke(); return true;
        }
        public bool Leave()
        {
            if (Stage != RunStage.Recruit && Stage != RunStage.Event && Stage != RunStage.Rest) return false;
            Candidate = null; Stage = RunStage.Map; Changed?.Invoke(); return true;
        }
        public void PrepareBattle() { if (Stage != RunStage.Battle) return; foreach (var ally in party) ally.ResetBattle(); }
        public void RecordBattleVictory()
        {
            if (Stage != RunStage.Battle || battleDropResolved) return;
            battleDropResolved = true;
            bool drop = CurrentTile != null && (CurrentTile.kind == TileKind.Elite || (CurrentTile.kind == TileKind.Battle && random.Range(100) < 30));
            if (drop && EquipmentCatalog.Items.Length > 0) { BattleDrop = EquipmentCatalog.Items[random.Range(EquipmentCatalog.Items.Length)]; inventory.Add(BattleDrop); }
        }
        public bool FinishBattle(bool victory)
        {
            if (Stage != RunStage.Battle) return false;
            if (victory) RecordBattleVictory();
            foreach (var ally in party) ally.ClearBattleEffects();
            if (!victory) Stage = RunStage.Lost;
            else if (CurrentTile.kind != TileKind.Boss) Stage = RunStage.Map;
            else if (Chapter == ChapterCount) Stage = RunStage.Won;
            else { Chapter++; BuildMap(); Stage = RunStage.Map; }
            Changed?.Invoke(); return true;
        }
    }
}
