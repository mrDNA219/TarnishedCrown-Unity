# Tarnished Crown — Core Narrative Framework

## Weekly Sprint — Loose Ends

Small, immediate to-dos to pick up next session — not the big phased roadmap (see Master To-Do near the bottom), just what's actually loose right now. Check/update this first each session.

- [ ] Remove the two temporary seed lines in `CampSetup.Awake()` (Warrior's 5 somatic points + 1 Ruby medium) once real battle rewards feed these instead.
- [ ] Build the real Overworld map — the Overworld button in Camp still opens a placeholder panel.
- [x] Author more `SomaticNodeData`/`MediumData` content — each hero now has a distinct thematic slot flavor (Gilded Runes / Primal Brands / Astral Cicatrix / Living Yantra) to build out.
- [x] Optional cleanup: rename `SkillTreePanelUI.cs`/`GemSocketPanelUI.cs`/`GemData.cs`/`GemDatabase.cs` files (via Unity's Project window, not externally) to match their already-renamed classes (`SomaticTreePanelUI`/`MediumSocketPanelUI`/`MediumData`/`MediumDatabase`).
- [x] ~~Wire `TileStatusManager` into `BattleScene` for real~~ — was already fully wired (`grid`/`mapRenderer`/`Status Visuals`/`TurnManager.tileStatusManager`) as of the last commit; the actual gap was that nothing outside the `[ContextMenu]` debug hooks called `ApplyStatus`.
- [x] ~~Build Coronation Ground (King) as the first real ability calling `TileStatusManager.ApplyStatus`~~ — new `TargetType.Ground` (any walkable tile, occupant-agnostic) + `InstinctiveTag.TileStatus` on `InstinctiveData`; `InstinctiveManager.ApplyImmediate` now calls `tileStatusManager.ApplyStatus`. `Assets/Data/Instinctives/CoronationGround.asset` (range 4, Blessed, duration -1/persistent) added to the King's instinctive list. Debug hooks left in place for manual testing. Note: Blessed still has no mechanical "ongoing buff" effect yet (visual + duration bookkeeping only) — that's a separate follow-up.
- [x] Naming collision to resolve: `TileStatusType.Cursed` (the new void-swirl shader status) and the still-unbuilt "Desecrated Ground" idea (Dark twin to Blessed, from the inter-hero-synergy brainstorm) are two different concepts sharing similar territory — decide whether Cursed *is* that Dark twin or something separate before building synergy interactions.
- [x] ~~Inter-hero tile-status synergy~~ — decided against the full GDD brainstorm list once checked against real `affects` flags: `Blessed`/`Blush` are Player-only and `Ignite`/`Cursed`/`Freeze`/`Douse`/`Quake` are Enemy-only, so pairs spanning the two (Blessed+Ignited) can never matter to the same unit, and `Charmed`/`Shocked` don't exist as statuses yet. Built 4 pairs: **Ignite+Freeze** ("Thawshock"), **Cursed+Douse** ("Blightwater"), **Freeze+Quake** ("Shatterquake") — damage bursts — plus **Douse+Blush** ("Rosevapor") — a healing vapor, since Blush tiles (Lover heals) and Douse tiles (Ground-targeted Liquefaction) can legitimately overlap despite the Player/Enemy split. Resolution is "detonate": both statuses consumed, tile clears to `None`, occupant takes a one-time damage or heal burst (`TileStatusSynergyData.isHeal`) — heal bursts gate to Player-type occupants only, damage bursts hit anyone. New `TileStatusSynergyData`/`TileStatusSynergyDatabase` (same shape as `TileStatusEffectData`/`Database`), detection lives in `TileStatusManager.ApplyStatus` (has to intercept before the overwrite), payoff fires from `TileStatusEffectManager.HandleSynergyTriggered` via new `OnStatusSynergyTriggered` event. **Still needed (asset/scene, mine to do):** author the 4 `TileStatusSynergyData` assets + one `TileStatusSynergyDatabase` asset, assign the database to `TileStatusManager.synergyDatabase` in `BattleScene`.
- [x] Somatic tree rework — nodes are now positioned constellation sockets (`SomaticNodeData.treePosition`/`icon`/`grantedInstinctive`), hero-restricted mediums (`MediumData.compatibleHero`) enhance a node's granted skill via new `InstinctiveModifier`s, save data is node-keyed (`HeroSaveEntry.nodeSockets`) instead of index-based. Old generic `MediumSlot.asset`/`UnlockMediumSlot` retired; `MediumSocketPanelUI.cs` deleted (folded into `SomaticTreePanelUI`). New editor tool: `Tactics/Somatic Tree Layout` for drag-placing nodes. **Still needed (asset/scene, mine to do):** delete `MediumSlot.asset` from each hero's `somaticTree`, author real per-hero nodes + themed mediums once art is ready, rewire `SomaticTreePanelUI`'s new fields in `CampScene.unity`, remove old `MediumSocketPanelUI` GameObject.
- [ ] Casting node-granted, medium-enhanced skills in battle — `ActionMenuUI.BuildInstinctivesPanel` still only reads the static `unit.data.instinctives` array; wiring in socketed node skills + `InstinctiveModifier` bonuses (via a runtime-cloned `InstinctiveData`) is deferred follow-up from the somatic tree rework above.

## Premise

*Tarnished Crown* is, at its heart, a game about the Jungian process of individuation — the return to psychological wholeness through the integration of the unconscious. The player character (the Tarnished/King) is not just fighting external enemies; the entire campaign structure is a symbolic journey toward wholeness, in which every major victory is an act of internal integration rather than simple conquest.

## The Four Pillars of Maturity

The four playable heroes represent Jungian archetypes associated with mature masculine psychology (drawing on the King/Warrior/Magician/Lover framework popularized by Robert Moore and Douglas Gillette's analysis of Jungian archetypes):

- **The King** — the Tarnished (protagonist). Represents order, centeredness, and the capacity to bless and generate life in one's kingdom. His shadow poles are Tyrant (abusive power) and Weakling (abdicating responsibility).
- **The Warrior** — currently the Knight. Represents disciplined action, courage, and the capacity to fight for something beyond the self. Shadow poles: Sadist and Masochist.
- **The Magician** — currently the Mage. Represents insight, knowledge, and transformation — the one who understands hidden processes. Shadow poles: Manipulator (Detached Manipulator) and Denying "Innocent One."
- **The Lover** — currently the Rogue (candidate for re-flavoring toward this archetype). Represents feeling, connection, sensation, and aliveness. Shadow poles: Addicted Lover and Impotent Lover.

Each hero's kit, story arc, and eventual shadow-confrontation boss should reflect their pillar and its particular failure modes, not just a generic "evil twin."

## Integrating the Anima

In Jungian psychology, the Anima is the unconscious feminine aspect of a man's psyche. Left unintegrated, it manifests as projection onto real people (idealization or demonization of women/partners), emotional volatility, and unhealthy relationship dynamics — the man is run by a part of himself he doesn't recognize as his own. When consciously integrated, the Anima becomes an inner companion: a bridge between external drive (the masculine, active, goal-directed pole) and inner creativity, intuition, and receptivity.

Mechanically, this becomes the game's spell-acquisition system: the instinctive system is upgraded by finding and integrating **Anima** — encountered and won by defeating specific Shadow bosses tied to each archetype's unresolved unconscious material.

## Shadow Bosses

The main boss encounters are not simply "stronger enemies" — each one **is** a fragment of one of the four heroes' shadow, externalized into a fightable form. Defeating a Shadow boss is not a violent conquest so much as a confrontation and reintegration: the boss's power, once faced, becomes available to the party as a new Anima/instinctive rather than simply disappearing. This gives every boss fight double meaning — narrative (the hero confronts a disowned part of themselves) and mechanical (the party's toolkit visibly grows from that specific confrontation).

## Light/Dark Anima System

Every Anima won from a Shadow boss is not a single ability — it's a **pair**: a Light variant and a Dark variant sharing one `animaFamilyId`, occupying the same slot in the action menu. The player (or context) chooses which face of it to cast. This mirrors the Jungian point that shadow material isn't inherently evil — it's power either way; the question is whether it's wielded consciously (Light) or compulsively (Dark).

**Tracking: per-hero**, not party-wide. This is a deliberate narrative choice, not just a mechanical one — the four heroes are secretly fragments of one being, and that reveal is withheld until later in the story. Per-hero counters keep that secret mechanically invisible early on (each hero's light/dark drift looks like ordinary individual characterization) right up until the reveal recontextualizes it as one psyche's internal split all along. A shared meter would have given the game away early.

**Technical mapping (data model in place; tracking/persistence deliberately deferred):**

- Each Anima ships as a pair of `InstinctiveData` assets sharing an `animaFamilyId`, plus a new `AnimaAlignment { None, Light, Dark }` field. `None` isn't a placeholder — it's the permanent home for ordinary, non-Anima instinctives learned through whatever future non-Anima learning system gets built (leveling, trainers, etc.). **Implemented in `InstinctiveData.cs`.**
- Per-hero alignment counters and Shadow-boss difficulty tiers (Harmonious/Volatile/Corrupted) still need a place to live across a whole playthrough — that's real persistence-layer work (this project currently has no save system and no overworld/hub scene chaining battles together, just `MainMenu` → `BattleScene`). Deliberately **not built yet** — comes together with the general persistence layer later, rather than being special-cased for this one system now.

## Instinctives Board

A first pass at archetype-thematic instinctives, mapping each pillar's psychology onto tactical roles. Light/Dark pairs are called out where they demonstrate the alignment system well; not every entry needs a pair (regular/`None`-alignment spells, like the current placeholder `Fireball`, are still valid and expected).

**King (Tarnished) — command & sacrifice**

Tactical identity: buffs/protects allies at personal cost; area control from presence, not raw damage.

- **Royal Decree** — target ally immediately gets bonus AP. *(Light)* Dark twin **Conscription** — same effect, but it's compulsory: the ally is forced to act now, even mid-enemy-turn, whether they wanted to or not (blessing vs. command).
- **Steady the Realm** — AoE damage reduction for allies in radius for a turn.
- **Noblesse Oblige** *(Light)* — King intercepts damage meant for a nearby ally. Dark twin **Scapegoat** — redirects damage from the King onto a weaker nearby ally instead (Tyrant using others as a shield).
- **Coronation Ground** — claims a tile as "blessed"; allies standing on it get a small ongoing buff each turn they remain.
- **Judgment** *(Light)* — holy damage nova centered on the King, striking all enemies in a radius. Dark twin **Damnation** — same nova, but also clips a small amount of damage onto the King's own nearby allies (the Tyrant's wrath doesn't distinguish subject from enemy).
- **Radiant Strike** *(Light)* — single-target holy damage plus a brief defense buff to the King (righteous force that also protects the one who wields it). Dark twin **Iron Verdict** — same base damage, but deals bonus damage to already-wounded (low-HP) targets — an executioner's finishing blow, no mercy for the weak.

**Warrior (Knight) — protection & retaliation**

Tactical identity: melee tank, punishes attackers, controls who gets hit. (`TauntingShout` already fits this well as a starting kit piece.)

- **Guardian's Oath** *(Light)* — taunt + shields the taunted enemy's target. Dark twin **Provoke** — taunts, but the Knight takes bonus damage while it's active (draws aggro through self-punishment, not protection).
- **Iron Resolve** — self-buff: reduces next hit taken, then auto-counterattacks.
- **Reckless Charge** — dash + melee in one action. *(Light)* keeps partial guard during the charge; Dark twin drops all defense for the charge (pure aggression, no restraint).
- **Stand and Fight** — can't be moved/displaced this turn, gains defense.
- **Rallying Cry** *(Light, Shout)* — AoE ally buff to attack or AP within radius. Dark twin **Battle Frenzy** — same buff, but affected allies take minor recoil damage on each attack this turn (Sadist/Masochist bleeding into the whole party, not just the Knight).
- **Warhorn Blast** (Shout) — cone/radius knockback or stagger, disrupting enemy formations rather than dealing damage.
- **Overrun** (Athletic, breaks the AP mold) — the Knight may move through enemy-occupied tiles this turn, ending adjacent to a new target — pure momentum, ignoring normal movement blocking.
- **Second Wind** (Athletic, breaks the AP mold) — if the Knight defeats a unit this turn, immediately refund one AP — relentless follow-through rewards aggression with more turn.
- **Sweeping Blow** (signature AoE-melee) — the Knight's next melee attack, regardless of which weapon is equipped, strikes every adjacent enemy instead of one. This is the Warrior's defining mechanic: he's the only hero who can turn any melee weapon into an AoE weapon.

**Magician (Mage) — insight & transformation**

Tactical identity: information warfare and battlefield manipulation, not just elemental damage. (Keep `Fireball` as a `None`-alignment generic spell — good use case for that slot.)

- **Insight** *(Light)* — reveals an enemy's weakness, granting an ally bonus accuracy/crit against it. Dark twin **Whispers** — forces an enemy to attack a random ally or enemy instead (same "seeing into someone" premise, weaponized vs. shared).
- **Transmute Ground** — temporarily changes a tile's terrain type (e.g. Cursed↔Grass) — hidden processes made visible/malleable.
- **Ward** — removes a debuff and grants brief immunity to a specific damage type (understanding a threat well enough to neutralize it).

**Elemental spells (new focus):** five powerful elemental attacks — Fire, Water, Lightning, Ice, Earth — each striking a tile/area and leaving a lingering tile status that later attacks can read and build on. This turns the battlefield itself into a resource the Magician accumulates advantage from, not just a damage-type reskin.

- **Firebrand** (Fire) — damage to a target tile; leaves a **Burning** status (damage-over-time to any unit standing there) for a few turns.
- **Tidecall** (Water) — damage to a target tile; leaves a **Soaked** status. No bonus on its own — it's a setup for Lightning.
- **Stormcall** (Lightning) — damage to a target tile; if the target or adjacent tiles are **Soaked**, the attack chains to every soaked tile in range for bonus damage. The signature combo payoff.
- **Frostbind** (Ice) — damage to a target tile; leaves a **Frozen** status (reduced move range for any unit that starts its turn there). Casting Firebrand into a Frozen tile detonates it for bonus "thaw-shock" damage instead of applying Burning — a second combo, running the opposite direction of Water→Lightning.
- **Tremor** (Earth) — damage to a target tile; leaves **Cracked Ground** (difficult terrain — costs extra movement to cross, or reduces defense for anyone standing on it). Less about chaining into other elements, more a standalone zone-control tool.

This is a genuinely new mechanical system, not a reskin of existing damage spells — `Tile`/`MapGrid` currently bake `TileType` in at generation with no transient status layer, so this needs a lightweight temporary-status overlay (e.g. a per-tile status + remaining-turns count) rather than a rework of terrain generation itself. See To Do list.

**Lover (Rogue, pending re-flavor) — two real build paths**

Two build paths, both pulling from the same Light/Dark chassis — a proof that the system generalizes rather than being bespoke per hero.

**Healer path** (feeling as care):

One rule ties the whole healer kit together: **the Light version of a heal targets an ally and heals; the Dark version retargets to an enemy instead and deals equivalent damage.** Same underlying "connection" energy — redirected outward as harm rather than reinvented as a new effect.

- **Tender Touch** *(Light)* — single-target heal. Dark twin **Cruel Touch** — Enemy-target, deals equivalent damage.
- **Shared Warmth** *(Light)* — heal that scales up the more allies are clustered nearby. Dark twin **Consuming Cold** — Enemy-target damage that scales with nearby enemy clustering (punishes them for grouping up instead of rewarding allies for it).
- **Devotion** *(Light)* — heal + cleanse a debuff. Dark twin **Smothering** — retargets to Enemy: damage + silence next turn (love that suffocates, turned into control of a target rather than care for one).
- **Mending Vow** *(Light)* — heal + a small damage-absorb shield. Dark twin **Broken Vow** — Enemy-target damage + brief isolate (can't be assisted or healed by other enemies for a turn).
- **Circle of Care** *(Light)* — heal-over-time applied to all adjacent allies. Dark twin **Circle of Suffering** — damage-over-time applied to all adjacent enemies.
- **Second Chance** *(Light)* — revives a fallen ally at partial HP. Dark twin **Last Rites** — Enemy-target, heavy bonus damage against an already low-HP enemy — a finishing blow that denies them the second chance the Light version grants an ally.

**Enchanter path** (feeling as charisma/danger):
- **Charm** — target enemy attacks a random other enemy this turn.
- **Alluring Aura** — passive: nearby enemies preferentially target the Lover over squishier allies (an inverse-taunt via charisma instead of intimidation).
- **Heartstring** *(Light)* — tethers to an ally, sharing healing/buffs between them. Dark twin **Possess** — same tether mechanic aimed at an *enemy* instead: damage the Lover takes is mirrored onto them (obsessive attachment, not partnership).
- **Conjure the Beloved** (summon) — the Lover manifests a temporary illusory companion on an empty adjacent tile: low stats, can't attack, exists mainly as a target. This is a direct mechanical callback to the Premise section — an unintegrated Anima's classic failure mode is projection, idealizing the feminine onto an external figure, and the Beloved *is* that projection made literal and fightable-around.
- **Object of Desire** — while the Beloved is active, any enemy currently affected by Charm or Alluring Aura redirects its attacks to the Beloved instead of the party. This is the payoff the enchanter path was missing: she doesn't just redirect one enemy's attack for a turn, she makes charmed enemies fight over an object of her making instead of her allies.

Summoning is a new mechanical capability — `InstinctiveManager` currently only resolves Self/Enemy/Ally/EmptyTile targeting with immediate/offensive effects, it has no concept of spawning a new targetable unit mid-battle. See To Do list.

**Open question**

Do the current starting kits stay as-is (Fireball, Taunting Shout, Shadow Step, Fairy Fire — currently more "generic RPG" than archetype-thematic) or get swapped for one of the above from day one?

## The Somatic Tree

The passive progression system (`SomaticNodeData`, unlocked via `GameSession.TryUnlockSomaticNode`, granting medium-modifier slots through the `UnlockMediumSlot` effect) isn't one generic "socket" system reused identically across all four heroes — each hero's somatic tree unlocks a different kind of slot, thematically bound to their archetype and body. The items that go into these slots are called **Mediums** — not generic gems.

- **The King (Tarnished) — Gilded Runes.** He places gilded runes directly into his own skin.
- **The Warrior — Primal Brands.** Brands in the shapes of animals.
- **The Magician — Astral Cicatrix.** Scarring that requires celestial acids to inscribe.
- **The Lover — Living Yantra.** Yantra worked in different dyes and inks.

SOMATIC TREE NODES: 
Alchemy (Magician – Celestial Acids)InfusionMeltCorrodeVaporPurgeCatalystAcidityDissolveSecretionCausticMutationFumeVenomVolatileLiquefyToxicityOsmosisTransmutationCosmic-BloodSingularity2. 
Primal (Warrior – Animal Brands)InstinctProwlScentFerocityReflexHideMawStrikeAgilityTenacityHowlCarnageAlphaFrenzyResilienceSavageryCallusApexBeast-FormAvatar3. 
Resonance (Lover – Tattoos)BondPulseEchoSyncEmpathyHarmonyLinkTetherShared-FleshConduitDevotionTransferAffinityAttunementTelepathyFeedbackShieldingFusionSoul-BindImmortality4. 
Bulwark (King – Metallurgy)HardenPlateForgeGildedTemperedAnvilCrestAlloyWeightDensityIron-SkinIngotCastBastionUnyieldingFortifyCarapaceSovereignJuggernautFoundry


Mechanically these are still the same underlying slot system (`SomaticNodeData` → `UnlockMediumSlot` → `GameSession.SocketMedium`/`UnsocketMedium`, resolved through `MediumData` modifiers) — right now only the name/flavor of the slot differs per hero, not the rules.

## The Ending: Premature Integration & the Final Boss

At a certain point late in the story, the party works out that integration/fusion is actually possible — and they believe it's the key to defeating what they believe is the final threat. Out of urgency (and a little hubris), they attempt it before it's actually earned.

**The fusion goes wrong.** The four pillars fuse into one being — a perfected, golden composite of the King — but it's a spiritual bypass, not real integration: classic Jungian **ego inflation**, where the ego prematurely identifies with the Self before the shadow-work is actually finished. This being ("The Inflated Self," working title) is the boss the player actually fights next, and its moveset/difficulty tier is a direct readout of the party's accumulated Light/Dark balance across the whole playthrough (Harmonious/Volatile/Corrupted) — the mechanic *is* the boss's characterization.

**Immediately after defeating it — severely weakened** (no combined Anima, reduced HP/AP, no rest between fights, party visually stripped back down to the King alone) — the party must face the **true final boss**, which is not a personal shadow at all. It's a manifestation of something real and destructive out in the world itself — external, structural, not fixed by anyone's inner work.

**The point of the ending:** the party was never going to achieve perfect, literal integration — no one does. That's human, and it's okay. The story isn't a bait-and-switch that punishes the player for failing to be whole; it's the reveal that "achieving wholeness" was never actually the source of their power in the first place. What carries them into the true final fight, weakened and incomplete, is the same thing that carried them the whole game: the decision to keep trying, to act rightly even without certainty or completeness. That choice — not any finished state of the self — is where the power actually comes from.

## The Egregore — The True Final Boss (Resolved)

The true final boss is the **Egregore**: a massive, shifting amalgamation of the game's human NPCs (and potentially the player's own fallen units), possessed by raw, uncontained archetypes that have abandoned their own symbolic containment (temples, altars, myth) and flooded directly into human flesh and minds, ungoverned. This satisfies the constraint the Open Decision below used to flag — it is not another facet of the King's own shadow. It's the externalized, structural consequence of the collective psyche itself shattering under archetypal possession, not one man's unconscious. It is the dark mirror of the individuation the player has spent the whole game pursuing consciously: integration seized by force, at the scale of a whole society, instead of earned by one soul.

**Three phases, each a further stage of psychic collapse:**

1. **The Pantheon of the Possessed.** The possessed remain separate individuals, but each is fully inflated with a stolen archetype — every one of them believes themselves a god.
2. **The Wotan Pandemic.** They lose their individual identities entirely and merge into a single hive-mind, driven by pure uncontained instinct. (Named for Jung's 1936 essay "Wotan," on the archetype of an untamed war-god seizing a nation's collective psyche — the real-world referent for exactly this phenomenon.)
3. **The Ultimate Integration.** The final merge: a single horror that bleeds pure cosmic/archetypal energy — uncontained "integration" taken to its most literal and monstrous extreme.

### Foreshadowing — The Cosmic Gamble

Before the party's story begins, three gods debate their coming migration into the world of men — the actual root cause of the Egregore, seeded at the very start:

> **The Orderly God** (holding a Cube/Hexahedron): "Our temples crumble below. The mortals no longer build stone altars to hold our weight."
>
> **The Chaotic God** (holding an Icosahedron): "Then let the altars crumble. The stone was always a cage. It is time to bleed into the clay of their flesh."
>
> **The Sovereign God** (holding a Tetrahedron): "If we fall into their blood, we will fracture. They will mistake our anger for their ambition. They will mistake our beauty for their lust."
>
> **The Orderly God**: "Let the dice decide how deeply we scatter. Cast the geometry. Divide their world before we divide their minds."

**Mechanical hook — this scene *is* the Overworld's world-gen.** The gods casting the Platonic solids isn't just flavor sitting beside the procedural generation system — it's the same event. The "cosmic gamble" described here is the in-fiction reason the Overworld biome layout is procedurally rolled each time: the gods aren't picking a fixed destination, they're gambling *how deeply they scatter* into the world. This is also the resolution to the fixed-vs-random biome tension raised during the Overworld brainstorm — biome placement is a literal consequence of this scene, not an arbitrary RNG call bolted on separately from the story.

Only three of the five Platonic solids are named/cast so far (Cube, Icosahedron, Tetrahedron) — the Octahedron and Dodecahedron are still unclaimed, in case a fourth/fifth god or a later escalation of the gamble wants them.

## Master To-Do — Full Implementation Scope

The scope of this design has grown well past the original shader-suite project. This section consolidates every implementation thread from the sections above (replacing the old separate "Open Questions" and "To Do" lists) into one dependency-ordered roadmap — open decisions first, since several phases below can't start until they're resolved, then four implementation phases.

### Open Decisions (resolve before the work below can proceed)

- [ ] Shadow boss roster shape — does each archetype get two separate bosses (one per shadow pole) or one dual-aspect boss that oscillates between poles? Blocks Phase 2's boss-building work and the Shadow-duality gimmick in Phase 1.
- [x] ~~Concrete identity of the true final boss~~ — **Resolved: the Egregore** (see "The Egregore — The True Final Boss" section above). Three-phase fight (Pantheon of the Possessed → Wotan Pandemic → Ultimate Integration); foreshadowed via the gods' "Cosmic Gamble" prologue scene, which also doubles as the in-fiction justification for the Overworld's procedural biome generation.
- [ ] Starting kits — keep the current placeholders (Fireball, Taunting Shout, Shadow Step, Fairy Fire) or swap to archetype-thematic instinctives from the Instinctives Board now? Blocks part of Phase 2's content authoring.
- [ ] Rogue → Lover re-skin — final name, visual identity, and which of the two build paths (Healer/Enchanter) is the "default" kit vs. an alternate.

### Phase 0 — Foundational Architecture (blocks almost everything below)

- [x] **Persistence layer.** `PartySaveData`/`HeroSaveEntry`/`InventoryEntry` (`Assets/Scripts/Save/PartySaveData.cs`) are the JSON-serializable save shape; `SaveSystem` reads/writes them to `Application.persistentDataPath` via `JsonUtility`; `GameSession` holds the live in-memory copy during play and is the one thing all gameplay code reads/writes through. `MainMenuUI.Awake()` loads any existing save at boot.
- [ ] **Overworld/hub scene.** Still just `MainMenu` → `BattleScene` — no scene exists yet to chain battles together, spend somatic points, or socket mediums outside of battle. The persistence layer above is ready for it; this is now the remaining Phase 0 gap.
- [ ] **Anima acquisition system.** `HeroSaveEntry.unlockedAnimaIds` exists in the save shape, but nothing populates it yet (no Shadow boss grants one) and `UnitLoader` doesn't merge unlocked Anima into a hero's usable instinctive list at battle start — it still only reads `UnitData.instinctives`.
- [x] **Per-hero Light/Dark alignment tracking.** `GameSession.RecordAnimaCast` is hooked into `InstinctiveManager.HandleTileSelected` at the point a cast is confirmed valid — the one true choke point, rather than duplicating the hook in both `ApplyImmediate` and `ApplyOffensive`. Alignment lives on `HeroSaveEntry`, keyed by `UnitData.unitName`.
- [x] **Traditional XP/leveling system.** `UnitData` now carries level-1 base stats plus a `StatGrowth` (`hpPerLevel`/`attackPerLevel`/`defensePerLevel`/`speedPerLevel`) and `xpReward`; `GetStatsAtLevel(level)` derives effective stats on demand rather than the save file storing computed numbers. `LevelingCurve` (ScriptableObject, `Assets/Scripts/Entities/Units/LevelingCurve.cs`) is the tunable XP-per-level formula. `Unit.GainXp` levels up (growing HP by the delta, not a free full heal) and `CombatManager.HandleUnitDeath` awards `xpReward` to whichever player unit lands the kill (melee/ranged/instinctive all credit correctly now). `CombatManager`, `TurnManager`, `EnemyAI`, `StatusBar`, and `UnitStatusUI` all read Unit's effective stats now, not `UnitData`'s flat template values.
- [x] **Somatic tree + medium socket system (data model + service API).** `SomaticNodeData` (per-hero tree nodes, prerequisites, point cost, currently one effect: `UnlockMediumSlot`) and `MediumData`/`MediumDatabase` (stat-modifier Mediums, id-keyed lookup) are authorable ScriptableObjects. `GameSession.TryUnlockSomaticNode`/`SocketMedium`/`AddMediumToInventory`/`ResolveSocketedMediums` are the full API surface; socketed Mediums already apply to a hero's effective stats via `Unit`'s constructor. **Now has a real UI** — the Party & Upgrades screen in Camp (`PartyUpgradesUI`/`SomaticTreePanelUI`/`MediumSocketPanelUI`).
- [x] **Save commit on battle end.** `SaveCommitManager` listens for `BattleState.Victory` and calls `GameSession.CommitBattleResults` (awards somatic points for levels gained this battle) then `GameSession.Save()`.

### Phase 1 — New Gameplay Systems (one per archetype's signature mechanic)

- [x] **Elemental tile-status system (Magician).** `Tile`/`MapGrid` bake `TileType` in at generation with no transient status layer. Needs a lightweight per-tile status + remaining-turns overlay (Burning/Soaked/Frozen/Cracked Ground) that combat reads on cast to apply combo bonuses (Lightning into Soaked, Fire into Frozen).
- [ ] **Unit-summoning capability (Lover/Enchanter).** `InstinctiveManager` currently only resolves Self/Enemy/Ally/EmptyTile targeting with immediate/offensive effects — no concept of spawning a new targetable unit mid-battle. Needed for Conjure the Beloved + Object of Desire.
- [ ] **AoE-melee resolution (Warrior).** Sweeping Blow needs melee resolution to hit all adjacent enemies rather than one target, regardless of equipped weapon — current melee-attack path is single-target only.
- [ ] **Distinct Shadow boss death/integration beat.** `CombatManager.HandleUnitDeath` currently treats every kill identically. Flag Shadow bosses (`isShadowBoss`, `grantedInstinctive` on their `UnitData`) and branch into a short integration sequence — the boss's form breaks apart and the Anima visibly transfers to the hero — before falling into the normal Victory state.
- [ ] **Shadow-duality boss AI gimmick.** If the Open Decision above lands on dual-aspect bosses: have one boss oscillate mid-fight between its two shadow poles (e.g. aggressive-Tyrant vs. passive-Weakling patterns) via `EnemyAI`'s existing coroutine-driven turn behavior.

### Phase 2 — Content Authoring

- [ ] Author all designed `InstinctiveData` assets from the Instinctives Board (~30 spells across 4 heroes, most as Light/Dark pairs sharing an `animaFamilyId`).
- [ ] Author actual `SomaticNodeData` trees (one per hero) and `MediumData` content — the systems exist but there's no real content in them yet.
- [ ] Implement the starting-kit decision from Open Decisions above.
- [ ] Design and build the full Shadow boss roster per the roster-shape decision above.
- [ ] Build "The Inflated Self" fusion boss, with its three difficulty-tier variants (Harmonious/Volatile/Corrupted) reading off accumulated party alignment.
- [ ] Biome ↔ archetype mapping — reuse the existing terrain/shader suite as each Shadow confrontation's setting rather than pure aesthetic dressing (Warrior→Molten/Volcanic, Magician→Cursed/Smoke, Lover→Water/Ice, King→bespoke throne biome or Snow/Stone).
- [ ] Re-skin Rogue → Lover (name, visuals, kit assignment) per the Open Decision above.
- [ ] Decide the fate of `Item.cs`/`Unit.inventory` — found as unused scaffolding (a plain, non-ScriptableObject class with no consumers) while building the medium system. Either build it out consistently with the rest of the data model (ScriptableObject-based, like `MediumData`/`WeaponData`) or remove it if mediums/equipment supersede it.

### Phase 3 — Narrative & Endgame

- [ ] Decide and write the fragment-reveal beat — when and how the player learns the four heroes are pieces of one being.
- [ ] Build the opening "Cosmic Gamble" prologue scene (the three gods casting the Platonic solids) — decide its actual presentation (cutscene, narrated text, playable?) and how the roll it depicts feeds the Overworld's real generation seed.
- [ ] Build the Egregore fight — three phases (Pantheon of the Possessed → Wotan Pandemic → Ultimate Integration). See "The Egregore — The True Final Boss" section above.
- [ ] Build the weakened-transition mechanic between the Inflated Self fight and the true final boss (no combined Anima, reduced HP/AP, no rest between fights, party visually stripped back to the King alone).
- [ ] Overworld/hub visual progression reflecting the King's psychological state as integration proceeds (depends on the Phase 0 hub scene).
- [ ] Write each hero's individual arc reflecting their specific shadow poles, not a generic "evil twin."
