# Turn Battle

Open this folder as a Unity 6000.4.5f1 project, open `Assets/Scenes/Battle.unity`, and press Play. Choose a tile on the map to begin; in battle, drag a card onto an enemy body or an action above it; use End Turn to let surviving actions resolve.

`Assets/TurnBattle/Example Encounter.asset` contains five recruitable allies (six skills each), enemies, and enemy action rules. An action rule contributes `count` actions when its health and turn conditions match. Rules stack, so several may be active at once. Add or remove enemies to try encounters of one to five. All numbers and portraits/icons are editable in the Inspector.

The Battle View component holds optional background, frame, button sprites, and font references. Frame sprites can use Unity's sliced sprite borders; the encounter contains character portraits and skill icons. The UI is built using a screen-space Canvas at runtime and scales from 1920x1080. Keep legible art and borders when replacing placeholders. The example uses the bundled NanumGothic font for Korean text.

The pure battle state in `BattleSession` is separate from Canvas presentation. `IRandomSource` permits deterministic tests, and enemy rules are evaluated at the beginning of each player turn. `BattleView` displays the state and sends card and end-turn commands. Additional effect types and target-selection strategies can be introduced in the domain layer before presenting them in the UI.

If the sample scene is missing, run `Turn Battle > Create Example Scene` in the editor. This recreates the scene and sets it as the build scene, while preserving an existing Example Encounter asset.

## World characters and battle layout

Allies appear on the left and enemies on the right. Each character is a persistent world-space GameObject; the Canvas supplies the health bar, enemy action targets, and cards. In the encounter asset, assign a `battlePrefab` (prefer a SpriteRenderer/Animator prefab, centered at its root) to each ally or enemy. When no prefab is assigned, the portrait is used as a world sprite; if neither exists, a colored placeholder is displayed. The Battle View background sprite fills the battle camera. Cards remain at the bottom.

Prefab size is controlled by the prefab itself; use roughly 1.3 world units in height and center the visual around its root to align with its health and drop UI. UI positions use normalized screen coordinates so they stay aligned with the actors as the screen size changes.

The example scene uses copies of CardOpen sprites in `Assets/TurnBattle/Art`: five allies and three enemy sprites, plus `SimpleBackground`. Edit the portrait fields in the encounter asset and the background sprite on Battle View to replace them. The copies do not alter the original CardOpen project. Allies are arranged in one line on the left.

Enemy actions appear as circles above each enemy. The number above a circle is its current health and also the damage it will deal if it executes. Damaging an action reduces both its health and eventual damage; destroying it cancels the action. Multiple actions can be scrolled horizontally. Set the initial value with the enemy skill's health field in the encounter asset.


Enemy skills support Single and All Allies target modes in the encounter asset. All Allies damages every living ally for the action's remaining health. Its preview uses a solid arrow for the primary target and dashed arrows for other living allies. Enemy 3's Sweep demonstrates this mode.


Ally skills can use Single or All Enemies target mode. Area cards show ALL DMG. Dropping one on an enemy body damages all living enemies; dropping it on an enemy action damages that action, and only if it is destroyed applies the full damage to all living enemy bodies. Dashed gold arrows preview the additional enemies when body damage will occur.


Enemy skill descriptions can be edited in each enemy action rule's Description field. Hovering or clicking an action shows its name, description, and current power in the upper-right panel. Assign a font supporting the intended language to Battle View when using localized descriptions.


Ally skill Description fields appear in the upper-left panel when hovering, clicking, or targeting with a card. Clicking pins the panel; hovering another card temporarily previews it. Consuming the pinned card or ending the turn clears the selection.


While targeting, enemy action health and predicted body health flash between current and remaining values. BREAK and DEFEAT identify lethal hits. Area previews follow the same targeting rules as actual damage and disappear when targeting ends.


Each ally can have optional Prepare Sprite and Attack Sprite fields in the encounter asset. Dragging that ally's card shows the prepare pose, cancelling returns to idle, and a successful card use briefly shows the attack pose with a lunge. The original four allies use generated pose sprites; 백마법사 uses the supplied idle sprite with the standard lunge animation. Sprite swapping applies to the built-in sprite visual; custom prefabs retain control of their own appearance.


The first ally is 저격수: 저격 x1 (12 damage), 난사 x2 (4 damage and 1 bleed per hit, plus one extra hit on a random valid enemy body or action), and 견제 x3 (4 body damage; 7 against an enemy action). When 견제 breaks an action, its follow-up body damage remains 4. The immediate targeting preview covers the selected hit; 난사's extra target is chosen after that hit. The battle scene uses the NanumGothic font copied from far-and-wide to render Korean text.


The second ally is 마법사: 전격 x1, 화염구 x2, and 지팡이 치기 x3. 전격 deals its primary 5 damage, then deals 5 to each surviving action of the chosen enemy, including the originally selected action if still present. Each action broken by either hit triggers the usual 5 body damage. 화염구 deals a primary 3 damage and then 3 to every living enemy body, including the selected enemy. Fireball also applies 4 burn to every surviving enemy. Target previews use the same deterministic calculation as the actual hit.


The third ally, 마검사, starts with two fire enchantments, two water enchantments, and two 배기 skills. The level-up active upgrade can add one 마법 부여(전기) card. Using an enchantment on the spellblade applies it as a status and adds a 배기 to hand. Fire increases 배기 damage by 2 and applies 3 burn; water makes 배기 hit all enemies; lightning adds the effective 배기 damage to every prepared action of each enemy hit. Enchantments persist through turns until replaced or battle end. Without 조화, one is active; with 조화, up to two are active and applying a third replaces the oldest. Status icons, hover descriptions, card text and damage previews show the active effects.


The fourth ally is 기사: 기사의 일격 x1 (10 damage, gain a fresh copy when it breaks an enemy action), 격돌 x2 (4 damage, plus 4 against actions targeting the knight, including all-allies attacks), and 배기 x3 (5 damage). Breaking an action applies the skill's base damage to its owner. Forecasts include 격돌's conditional action damage.


During card targeting, a green glow marks the user, a yellow glow marks valid targets, and invalid character sprites are gently dimmed. The indicators are non-interactive and use the same validation rules as card use.




Burn stacks add together and are shown below health bars on allies and enemies. At turn end, enemy burn resolves before enemy actions; ally burn resolves after enemy actions. Burn deals damage equal to its current stacks and then halves, rounding down; it disappears at zero.


Bleed applications are independent. At turn end, enemy bleed resolves before enemy actions and ally bleed after them; each application deals 5 health damage and loses 1 strength; the status display shows each application and its own strength separately.



During a run, a direct killer earns 1 XP per enemy and living allies earn 2 XP on victory. Five XP grants a level and a choice of up to three unowned class or shared passives. Status-effect kills grant no kill XP. Select all pending passives before resuming combat or the victory screen. Between battles the run map preserves party health, level, XP and passives while clearing combat statuses and enchantments; New Run resets progress.

Each passive has one of five grades: 일반, 고급, 희귀, 영웅 or 전설. The grade appears in passive choices and ally details, with a matching color. Grades are descriptive and do not change the existing random selection probabilities; 대장 is 전설 but remains the guaranteed captain passive.

On each level up, choose either one offered passive or one available active upgrade. Current active upgrades increase one owned damaging card's base damage by 1 or exchange one owned 배기 for 깊게 배기 (6 damage and 1 bleed). Options are generated only from the leveling ally's owned cards. Each ally owns an independent skill list; a replacement affects one card and remains a 배기 for related effects. Changes persist for that ally during the run, and current hand and remaining draw candidates reflect upgrades selected in battle. The active choices are available from both battle and training-event level-ups; the system can support adding new skills when they are designed.

기사의 일격 refunds a copy after breaking an enemy action at most once per owner per turn. 기사 characters who own it can exchange one copy for 새로운 세상의 시작을 알리는 종을 친 바람 (15 damage). That upgraded attack creates one copy of itself when it breaks an enemy action or defeats an enemy, even if both occur in the same attack; its refund is not subject to the base skill's once-per-turn limit.


A new run begins with one random captain, the Captain passive and one random class passive. The party holds up to three allies, and each living ally draws two skills per turn from their own remaining owned skills; once all have been drawn, their candidates reset. Extra draws use the same pool, which starts fresh each battle. The captain draws an extra card each turn and gains one additional victory XP while alive. Each of three consecutive chapters has eight branching map rows followed by a distinct boss (nine stages total); party health, levels, experience and passives carry forward. Recruit tiles and encounter events offer unique companions; rest restores 30 percent health to living allies or revives one fallen ally at 30 percent. Recruits gain levels and passives based on chapter and row. The playtest roster includes 도적; a full party may replace a non-captain companion and the new member inherits the replaced weapon. Shop weapons are assigned immediately and can be exchanged between party members; a replaced weapon returns to the current shop.

Runs start with 30 gold. Winning a normal battle grants 25 gold, an elite battle grants 40, and a boss battle grants 50; recruiting or replacing an ally costs 30 gold, including recruits found through events. Gold carries between chapters and resets on a new run.

Equipment shops can appear on the third and seventh map rows. Each visit stocks one training weapon (+1 damage, 20 gold), upgraded weapon (+2 damage, 40 gold), leather armor (+4 maximum health, 20 gold), and upgraded armor (+8 maximum health, 40 gold). On the map, 장비 관리 opens the shared inventory; each ally can equip one weapon and one armor item. Equipment carries between chapters, returns to the inventory when an ally is replaced, and resets on a new run. Weapon bonuses apply to damaging skills and their previews; armor adjusts maximum health without reviving fallen allies.

The battle, map, roster and management screens use a shared storybook palette. Each ally has a distinct card color. The hand scrolls horizontally with the mouse wheel when there are many cards.



Normal run encounters use up to one configured enemy per living party member so the starting captain can fight alone; the guardian is a separate one-enemy encounter.


Battle formations center each team in its own side and adjust spacing and overlay widths to party and enemy counts. Allies and enemies remain in one row; status icons wrap as needed within each actor's available width.



Player multi-hit skills and enemy actions resolve one hit at a time. Enemy status damage resolves before enemies act, so enemies killed by burn or bleed cannot use their actions. Action-slot impacts and breaks show a brief Canvas effect; character hits flash and recoil.


All five sample allies have 18 base maximum HP. Each level adds 5 maximum HP and restores 5 current HP to a living ally; higher-level recruits begin with their level-scaled maximum HP. Fallen allies are not revived by leveling.


백마법사 has 가속마법 x1 (draw two random skills owned by a chosen living ally), 회복마법 x2 (heal a chosen living ally for 6), and 지팡이 치기 x3 (4 damage). Both support skills can target the caster and cannot target enemies or fallen allies. White mage also has three provisional class passives: 치유의 여운, 지팡이 숙련 and 평온한 마음.



Use 동료 정보 on the map or battle screen to inspect each ally's owned skills, card counts and passive descriptions; the detail window scrolls and can be closed with its button or Escape. Hover a status icon to see its icon, amount and effect description. Status hover targets do not intercept card drags.


Hovering a skill card with related statuses opens a non-interactive popup next to it with status icons and descriptions; the skill description remains in the upper-left panel. Skill definitions can declare related skill tags and related status kinds; direct status effects and active enchantments are included automatically.



Mana is a per-character combat status. Staff Strike grants 1 mana after a successful use; Lightning, Fireball, Heal and Haste consume 1 mana each. Without enough mana their cards act as the owner's Staff Strike, target enemies and grant mana. Cards in hand update when mana changes. Mana persists across turns and clears with other combat statuses between battles.

마법사 and 백마법사 can acquire one 마탄 through a level-up active choice. Its first hit deals 6 without spending mana; each remaining mana is spent one at a time on an additional hit against a randomly chosen living enemy body or prepared enemy skill. Each hit is animated separately. If all enemies are defeated, the sequence ends without spending mana on attacks that cannot occur.


The map scrolls vertically with the mouse wheel or by dragging. Elite encounters appear on rows four and seven as a higher-risk option; their enemies have increased health and action power.
