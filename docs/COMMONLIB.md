# spt-realism-common-lib Project Instructions

## Purpose
Shared infrastructure library for BepInEx mods targeting SPT. Provides common framework for patches, events, state management, configuration, and plugin lifecycle. Reduces complexity, improves compatibility, enables shared functionality across mods.

## Key Responsibilities
- **Event infrastructure**: Static event classes for gameplay events (PlayerEvents, ReloadEvents, InputEvents, PWAEvents)
- **Patch infrastructure**: ModulePatch base class for Harmony patching with SPT convenience libraries
- **State management**: MonoBehaviour-based state controllers for player, weapon, health, reload, audio state
- **Configuration system**: PluginConfig.cs with ConfigFile bindings and modifier system
- **Plugin registry**: PluginRegistry detects and manages dependent mods via BepInEx GUID
- **Module services**: contracts (interfaces) that let sibling modules read each other's data without referencing each other's DLLs (see "Cross-Module Data")
- **Modifier system**: FloatMultiplierSet (stacked float multipliers) and BoolGateSet (compound boolean gates) for runtime gameplay value modification
- **PatchPipeline**: Veto/Override pattern for coordinating behavior across mods/handlers without tight coupling

## Project Structure
```
spt-realism-common-lib/
├── Plugin.cs                    # BepInEx plugin entry point, patch initialization, static singletons
├── PluginBehaviour.cs           # Update/OnGUI, as a BepInEx 6 plugin is not a MonoBehaviour
├── PluginConfig.cs              # Configuration bindings and defaults
├── PluginRegistry.cs            # Detects other loaded mods by BepInEx GUID (lazy getters, don't read in Load)
├── Integration/
│   ├── ModuleServices.cs        # Register<T>/TryGet<T> registry + typed accessors returning null objects
│   └── IStanceInfo.cs           # Stance contract (provided by Stance-Overhaul) + NullStanceInfo
├── ConfigurationManagerAttributes.cs  # Config manager UI hints
├── Events/
│   ├── BaseEventHandler.cs      # Generic event raising with exception catching/logging
│   ├── PlayerEvents.cs          # Player lifecycle + gameplay events
│   ├── InputEvents.cs           # Input-related events (keybinds, scroll, etc.)
│   ├── ReloadEvents.cs          # Reload sequence events (each stage of reload)
│   └── PWAEvents.cs             # ProceduralWeaponAnimation lifecycle events
├── Patches/
│   ├── AimingPatches.cs         # ToggleAimPatch
│   ├── FiringPatches.cs         # ShootPatch
│   ├── InputPatches.cs          # KeyInputPatch1/2
│   ├── PlayerPatches.cs         # PlayerInitPatch, OnItemAddedOrRemovedPatch, walk/sprint speed, weight
│   ├── PWAPatches.cs            # UpdateWeaponVariablesPatch, PwaWeaponParamsPatch
│   └── ReloadPatches.cs         # All reload animation patches (20+)
├── ModifierHandlers/
│   ├── BoolHandlers.cs          # BoolGateSet/Handle system + static BoolHandlers registry
│   └── FloatHandlers.cs         # FloatMultiplierSet/Handle system + static StatModifiers registry
├── StateControllers/
│   ├── GlobalState/
│   │   ├── GameState.cs         # Global game state (IsInHideout, PlayerIsReady)
│   │   └── AudioState.cs        # Audio system state
│   └── InstanceState/           # Player-lifetime state (created on PlayerInitPatch)
│       ├── PlayerState.cs       # Player reference, FirearmController, PWA, movement flags
│       ├── WeaponState.cs       # Weapon class, ergo, weight, IsPistol, TreatAsPistol
│       ├── AimingState.cs       # IsAiming, PlayerCanAim (via BoolHandlers.CanAim)
│       ├── HealthState.cs       # Health state, injuries, overdose, dehydration, etc.
│       ├── HazardsState.cs      # Radiation, toxicity totals
│       ├── GearState.cs         # NVG, thermal, face shield, gas mask state
│       ├── FiringState.cs       # Firing-related flags
│       ├── SkillState.cs        # Skill stat buffs
│       └── ReloadState.cs       # Reload operation type tracking
├── PatchPipeline/
│   ├── Pipelines.cs             # Static registry of all pipelines (InputVetoPipeline, etc.)
│   ├── PatchVetoPipeline.cs     # Registered handlers can return true to block a patch
│   ├── PatchOveridePipeline.cs  # Registered handlers can return true to signal an override
│   ├── PatchOverrideHandler.cs  # Registered handlers run custom override logic
│   └── Subscriber.cs            # IDisposable subscription token for unregistering
└── Utils/
    ├── Cloner.cs                # ShallowClone<T>() via MemberwiseClone reflection
    ├── CurveDrawer.cs           # Debug utility for visualizing AnimationCurves in-game
    ├── Gizmos.cs                # Debug gizmo drawing utilities
    ├── MathUtils.cs             # Vector clamping, float/vector comparison helpers
    └── TimerUtils.cs            # TimeInterval, DelayTimer
```

## Core Components

### Plugin.cs (BepInEx Entry Point)
- Initializes on game start via `Load()` (BepInEx 6 `BasePlugin`)
- Registers its own MonoBehaviours in IL2CPP, adds the Realism enum members (`ItemStats/EnumMembers`) and starts reading the item stats (`ItemStats/TemplateStats`)
- Calls `EnablePatches()` to register all Harmony patches via `.Enable()`
- Calls `InstantiateInstanceControllers()` → adds game-lifetime MonoBehaviours with `AddComponent<T>()`, subscribes to `PlayerEvents.OnPlayerInitArgs` for player-lifetime components
- Static singleton references updated on player init:
  - `GameStateInstance`, `AudioControllerInstance` — game-lifetime, on the BepInEx object
  - `PlayerStateInstance`, `WeaponStateInstance`, `HealthStateInstance`, `HazardsStateInstance`, `GearStateInstance`, `FiringStateInstance`, `SkillStateInstance`, `ReloadStateInstance`, `AimStateInstance` — player-lifetime, on player.gameObject

### Event System
**Static event classes** provide loose coupling between patches and listeners:

| Class | Events |
|-------|--------|
| `PlayerEvents` | `OnPlayerInitArgs(Player)`, `OnPlayerInit`, `AimStateChanged`, `OnShotFired`, `OnWeaponDraw`, `OnItemAddedOrRemoved` |
| `ReloadEvents` | `WeaponStateReset`, `ChamberCheck`, `CheckAmmo`, `BoltActionPump`, `MalfFix`, `Rechamber`, `MagReload`, `QuickMagReload`, `NewMagInserted`, `CurrentMagRemoved`, `InternalMagReload` |
| `InputEvents` | `WeaponSwapInput`, `ToggleStepOutInput`, `ChangeStanceInput`, `ToggleBipodInput`, `ToggleLeftStanceInput`, `ToggleBreathingInput`, `ToggleShootingInput`, `ScrollInput`, `WeaponMountingInput`, `ToggleGogglesInput`, `ChangeScopeInput`, `ChangeScopeMagnificationInput` |
| `PWAEvents` | `OnUpdateWeaponVariables(FirearmController)`, `OnPWAInitialize(FirearmController)` |

**Event raising pattern**:
- Each event class has `internal static void Raise*()` methods
- These call `BaseEventHandler.RaiseEvent(event)` which catches and logs exceptions
- Patches call `Raise*` methods; listeners subscribe via `+=` / unsubscribe via `-=`
- Dependent mods subscribe in their own Load() or component OnAwake()

### Patch Pattern
All patches inherit from `ModulePatch` (SPT) and follow this structure:
1. Override `GetTargetMethod()` — use `AccessTools.Method(typeof(TargetClass), "MethodName")`
2. Add `[PatchPrefix]` or `[PatchPostfix]` static method
3. Call `new MyPatch().Enable()` from `Plugin.EnablePatches()`

**Common conventions**:
- Use `__instance` for the patched object
- Check `player.IsYourPlayer` — ignore AI/other players
- Private game members are public in the interop: use `__instance._field` directly. Harmony's `____field` injection and `AccessTools.Field` find nothing, as game fields are properties there
- IL2CPP inlines small methods and merges identical ones, so a patch on those never runs or runs for unrelated methods. The build warns about both (`SPT0001`-`SPT0003`)
- Our own MonoBehaviours need a `(IntPtr pointer) : base(pointer)` constructor
- Raise events via `Events.XyzEvents.RaiseXyz()`
- Apply modifiers: `StatModifiers.XyzSpeed.Apply(baseValue)` then clamp

### State Management
**Game-lifetime** (added in `InitGlobalComponents()`):
- `GameState`: Tracks `IsInHideout`, `PlayerIsReady` by polling `Singleton<GameWorld>.Instance` on a timer
- `AudioState`: Audio system state

**Player-lifetime** (added to `player.gameObject` in `InitPlayerComponents()`, triggered by `PlayerEvents.OnPlayerInitArgs`):
- `PlayerState`: Holds `Player` reference; exposes `FirearmController`, `PWA`, movement state (`IsMoving`, `IsSprinting`), `IsScav`, `WeaponIsReady`, `IsUsingStationaryWeapon`
- `WeaponState`: Weapon class flags (`IsPistol`, `TreatAsPistol`), ergo, weight, length, `BipodIsDeployed`
- `AimingState`: `IsAiming` (from PWA), `PlayerCanAim` (evaluated from `BoolHandlers.CanAim` gate set)
- `HealthState`: Health/injury state flags
- `HazardsState`: `TotalRadiation`, `TotalToxicity`
- `GearState`: `NVGIsActive`, `ThermalIsActive`, `FaceShieldIsActive`, `HasGasMask`
- `FiringState`: Firing state flags
- `SkillState`: Skill stat buffs (e.g., `AimSkillADSBuff`)
- `ReloadState`: Tracks reload operation type (`IsMagReloading`, `IsQuickReloading`, `ReloadAnimationSupportsActiveAim`, etc.)

**Access pattern** (from any mod):
```csharp
using static RealismCommonLib.Plugin;

var player = PlayerStateInstance.Player;
bool isPistol = WeaponStateInstance.TreatAsPistol;
bool isAiming = AimStateInstance.IsAiming;
```

### Configuration System
**PluginConfig.cs** defines all mod settings as `ConfigEntry<T>`:
- `InitConfigBindings(ConfigFile cfg)` — called from `Plugin.Load()`
- Each entry: `cfg.Bind(category, name, defaultValue, description)`
- Access: `PluginConfig.ConfigName.Value`

### Modifier System
Two modifier types for runtime value composition:

**`FloatMultiplierSet` / `FloatMultiplierHandle`** — stacks float multipliers:
```csharp
// Register a handle (on awake):
_myHandle = StatModifiers.MagReloadSpeed.Add(1f);

// Update the multiplier value each frame:
_myHandle.Multiplier = 1.25f;

// Apply all stacked modifiers (in a patch):
float result = StatModifiers.MagReloadSpeed.Apply(baseValue);

// Unregister (on destroy):
StatModifiers.MagReloadSpeed.Remove(_myHandle);
```

Static `StatModifiers` registry:
- Reload: `MagReloadSpeed`, `QuickMagReloadSpeed`, `CheckAmmoSpeed`, `CheckChamberSpeed`, `PumpBoltSpeed`, `MalfFixSpeed`, `RechamberSpeed`, `NoMagReloadSpeed`, `NewMagReloadSpeed`, `CurrentMagRemoveSpeed`, `InternalReloadModifier`
- Movement: `MaxWalkSpeedModifier`, `MaxSprintSpeedModifier`, `SprintAccelModifier`, `PreSprintAccelModifier`

**`BoolGateSet` / `BoolGateHandle`** — compound boolean gate (all handles must allow):
```csharp
// Register a gate handle (on awake):
_myGate = BoolHandlers.CanAim.Add(true);

// Block or allow:
_myGate.Allowed = false;

// Evaluate (returns false if any handle disallows):
bool canAim = BoolHandlers.CanAim.Evaluate();

// Unregister (on destroy):
BoolHandlers.CanAim.Remove(_myGate);
```

Static `BoolHandlers` registry:
- `CanAim` — gates whether ADS is permitted; checked by `AimingState.PlayerCanAim`

### PatchPipeline System
Used to coordinate patch behavior across handlers/mods without tight coupling.  
All pipelines are registered in the static `Pipelines` class.

**`PatchVetoPipeline<TContext>`**: Any registered subscriber returning `true` blocks the patch.
**`PatchOveridePipeline<TContext>`**: Any registered subscriber returning `true` signals an override is needed (only one override allowed — multiple overrides log an error).
**`PatchOverrideHandler<TContext>`**: Registered subscribers run custom override logic when an override is signaled.

Currently defined pipelines (in `Pipelines.cs`):
- `Pipelines.InputVetoPipeline` — veto input commands (e.g., suppress fire key)
- `Pipelines.InputOverridePipeline` — signal that an input command should be overridden
- `Pipelines.InputOverrideHandler` — run override logic for an input command

`InputContext` carries `ECommand` to identify which input event is being processed.

Registration pattern (subscribe in `RunOnAwake`, dispose in `RunOnDestroy`):
```csharp
private IDisposable _subscription;

public void RunOnAwake() =>
    _subscription = Pipelines.InputVetoPipeline.Register(ctx => ctx.Command == ECommand.ToggleShooting && ShouldVeto());

public void RunOnDestroy() =>
    _subscription?.Dispose();
```

### Utils
- **`Cloner.ShallowClone<T>(obj)`**: Invokes `MemberwiseClone` (the game's own for game objects) — used to clone game objects (e.g., Spring instances)
- **`TimeInterval`**: Throttle-timer; `Ready()` returns true once per interval
- **`DelayTimer`**: One-shot timer; `Start()` opens an `IsActive` window for `Duration`, `Update()` returns true on the frame it expires, `Stop()` cancels early
- **`MathUtils`**: `ClampVector`, `AreFloatsEqual`, `IsGreaterThan`, `IsLessThan` with epsilon tolerance
- **`CurveDrawer`**: In-game debug overlay for visualizing AnimationCurve shapes

## Public API

### For Dependent Mods
- **Events**: Subscribe to static events in `PlayerEvents`, `ReloadEvents`, `InputEvents`, `PWAEvents`
- **State**: Via `Plugin` static singletons (`PlayerStateInstance`, `WeaponStateInstance`, etc.)
- **Config**: `PluginConfig.ConfigName.Value`
- **Float modifiers**: `StatModifiers.XyzSpeed.Add(1f)` → `FloatMultiplierHandle`, update `.Multiplier`, remove on destroy
- **Bool gates**: `BoolHandlers.CanAim.Add(true)` → `BoolGateHandle`, set `.Allowed`, remove on destroy
- **Input pipelines**: `Pipelines.InputVetoPipeline.Register(...)` returns `IDisposable` subscription
- **Keybinds**: `ModKeybinds.Register(configEntry, EModBindType.Press | Hold)` → `ModKeybind`. See below.

### Keybinds (`RealismCommonLib.Keybinds`)
Every module keybind goes through this, never `Input.GetKey` on a `KeyboardShortcut`. Each bind is added to EFT's own input list (`InputPreset._workingKeyCombinations`), so mod and vanilla chords are resolved together by EFT's rule: when chords share a key, the one with more keys wins. Mod chords have no special priority and sort after vanilla chords of the same size, so EFT's bindings win ties. The exception is blind fire (`W`/`S + Alt`): it never takes `Alt` from a mod chord, so `Alt` binds still work while walking, as vanilla's `Alt` actions do. Smooth lean and side step still win `Alt` by the size rule. Identical chords both fire, as two identical EFT bindings do; a warning is logged.

```csharp
// Plugin.Load, once for the session (EFT's input runs in and out of raid)
ModKeybind patrol = ModKeybinds.Register(PluginConfig.PatrolKeybind, EModBindType.Press);

// in the module's own Update
if (patrol.ConsumePress()) { ... }   // once per press, only valid for the press frame and the next
bool held = activeAim.IsHeld;        // Hold binds only
```

- `Press` fires when the chord's last key goes down, in any order. `Hold` is held state, and can start mid-hold once a bigger chord lets go of the keys (EFT's `Continuous` behaviour).
- Setting `ModKeybind.Type` or changing the config entry rebuilds the list. A rebuild resets `IsHeld`; a chord still held reports a new press on the next frame.
- `ModKeybinds.SameChord(a, b)` compares two shortcuts' keys in any order.
- `ModKeybindRebuildPatch` (postfix on `InputPreset.UpdateBindings`) adds the binds back after each EFT rebuild.

### Event Subscription Example
```csharp
// Subscribe in mod Load() or component RunOnAwake()
RealismCommonLib.Events.ReloadEvents.MagReload += OnMagReload;

private void OnMagReload()
{
    // Custom logic
}

// Unsubscribe in OnDestroy() or RunOnDestroy()
RealismCommonLib.Events.ReloadEvents.MagReload -= OnMagReload;
```

### Accessing Player State
```csharp
using static RealismCommonLib.Plugin;

var player = PlayerStateInstance.Player;
bool isPistol = WeaponStateInstance.TreatAsPistol;
bool canAim = AimStateInstance.PlayerCanAim;
bool isAiming = AimStateInstance.IsAiming;
```

### Cross-Module Data (ModuleServices)
Contracts live in the common lib (`src/Integration/`). The module that owns the data registers an implementation in its `Load`; consumers read through a typed accessor, which returns a null object ("module not installed" values) when nothing is registered. Sibling modules never reference each other's assemblies, and load order doesn't matter because reads happen in raid.

```csharp
// provider (Stance-Overhaul Plugin.Load)
ModuleServices.Register<IStanceInfo>(new StanceInfoProvider());

// consumer (e.g. FOV-Fix), never null
bool altAim = ModuleServices.Stance.CanMoveGunToCamera;
```

| Contract | Provider | Members |
|---|---|---|
| `IStanceInfo` (`ModuleServices.Stance`) | Stance-Overhaul `StanceInfoProvider` | `CanMoveGunToCamera`, `IsLeftShoulder` |

Rules:
1. Contracts may only use common-lib, EFT, Unity or BCL types (e.g. no `EStanceType`, it lives in Stance-Overhaul; expose bools/weights instead).
2. Each contract ships with an internal null object; add a typed accessor on `ModuleServices` that falls back to it.
3. Keep contracts minimal: add members when a consumer needs them. Adding a member means rebuilding providers.
4. Providers use Unity's null check (`!= null`) on MonoBehaviours, never `?.` (statics like `StanceControllerInstance` can point at destroyed components after a raid).
5. Data every module cares about (weapon class, shoulder contact, firing state) goes on the common-lib state classes as settable properties (like `WeaponState.IsMachinePistol`), not on contracts. Modules push, the lib never references modules.
6. Cross-module notifications go on a common-lib event class (like `PWAEvents`), raised by the provider.

For third-party mods that can't register a provider, use an isolated soft-reference compat class: `Private=false` reference, `SoftDependency`, gate with `IL2CPPChainloader.Instance.Plugins.ContainsKey`, keep all optional types inside `[MethodImpl(NoInlining)]` method bodies of one class.

### PluginRegistry
Flags are lazy getters over `IL2CPPChainloader.Instance.Plugins`. Plugins that depend on the common lib aren't in it during the common lib's `Load`, so don't read these flags in any plugin's `Load`.

## Item Stats (server mod, schema)

**SPT 5.0:** the game is native code, so a prepatcher can't add fields to its classes. This plugin does that work itself:
- `ItemStats/TemplateStats` reads the `Realism*` keys the server mod writes into `_props` from `/client/items`, in the background at startup. `RealismTemplateProperties` offers them as extension properties with the 4.1 names, so `weaponTemplate.RealismWeaponAllowADS` still works in any file with `using RealismCommonLib.ItemStats;`. To add a stat, add its key and default there.
- `ItemStats/EnumMembers` adds the `EItemAttributeId` and `EArmorPlateCollider` members with `EnumInjector`. C# doesn't see them, so use the constants in `RealismCommonLib.Schema`.
- `src/Schema` holds the part of the shared schema the client needs. Keep its values equal to the server's copy.

The table and the "Client code reads the fields" paragraph below describe the SPT 4.1 setup. The server mod works the same way on both.

The common lib owns the custom item stats pipeline, through three sibling projects (added 2026-11-24, test case: four stats).

| Project | What it is |
|---|---|
| `spt-realism-common-lib-schema` | Shared source (no csproj), linked into the two below. `ItemSchemas` lists every legacy template key per `$type`: `Realism` (new client field), `Vanilla` (existing `_props` field) or `Known` (recognised, not applied yet). |
| `spt-realism-common-lib-prepatch` | BepInEx preloader patcher, the only one in the project. Adds each `Realism` field (`Realism*` names) to `ItemTemplate`/`WeaponTemplate`/`ModTemplate`, with constructor IL for non-CLR defaults, and the shared enum members (`ItemAttributeIds`, `ArmorPlateColliderTypes`). |
| `spt-realism-common-lib-server` | SPT server mod. `ItemStatsLoader` (`PostLoad + 100`) reads `templates/` (project, copied from legacy) then `user_templates/`. It selects one entry per item (last wins, `$override` overlays), resolves reskins, and writes values into the item DB: `Realism` fields go into `ExtensionData`, so they reach `_props` in `/client/items`. |
| `spt-realism-common-lib-server-tests` | xUnit tests for the SPT-free part of the pipeline. |

Client code reads the fields directly (`weaponTemplate.RealismWeaponAllowADS`). That's why this project compiles against `spt-realism-common-lib-prepatch/References/Assembly-CSharp.dll` (see the `update-patched-reference` skill). Fields today:
- `ItemTemplate.RealismAllowADS` (default true)
- `WeaponTemplate.RealismGunHasShoulderContact` (true)
- `WeaponTemplate.RealismWeaponAllowADS` (true)
- `ModTemplate.RealismStockAllowADS` (false)

- `ModTemplate.RealismStockKind` (int `Schema.StockKind`, default `None`; from legacy `ModType` by the `StockKind` rule, or `VanillaStock` by a class rule)

Mod `HasShoulderContact` is a vanilla field, written straight to `ModTemplate.HasShoulderContact`.

The schema source is also linked into this plugin, so `RealismCommonLib.Schema` (`StockKind`, `ShoulderContactRules`, `ItemAttributeIds`, `ArmorPlateColliderTypes`) is available to modules.

**Module template data (server, 2026-11-27):** a `Module(key, type, owner)` schema entry is template data that only its owner module acts on. The pipeline resolves it (overrides, reskins) but never writes it into the item. A module's server mod injects `RealismCommonLib.Server.ItemStats.ItemTemplateData` and reads `TryGetStringList` / `TryGetStringListMap` / `ItemsWith(key)`. It must run at `PostLoad + 200` or later, reference the common-lib server project with `Private=false`, and declare `ModDependencies` on `com.fontaine.spt-realism-common-lib`. First user: Plates Overhaul (`PlateHitboxes`, `PlateSlotHitboxes`).

**Plates install check:** `Patches/PlateTypesCheckPatch` warns (log + in-game notification) when templates use the custom plate types but the Plates Overhaul client isn't loaded (`PluginRegistry.PlatesOverhaulEnabled`, the same GUID pattern as the other modules).

**Facts derived from the stats (2026-11-25).** No policy; modules decide what to do with them:
- `ItemStats.WeaponRules.Evaluate(Weapon)` → `WeaponAdsInfo`, for any weapon: shoulder contact (gun stat or any shoulder stock, none while folded), stock allows face shield ADS, `FaceShieldAdsReason`.
- `WeaponState.HasShoulderContact`, `AllowsFaceShieldAds`, `FaceShieldAds`: for the weapon in hands, updated on weapon state changes. This replaced the vanilla protrudable check, so integral-stock weapons now have contact.
- `GearState.GearBlocksAds` / `AdsBlockingGear`: worn items (and their attached parts) with `RealismAllowADS = false` that are in effect. A toggleable face shield counts only while lowered. `OnGearStateChanged` also fires when this changes.

**Inspect panel rows:** `ItemStats.ItemAttributeRegistry.Register(Func<Item, IEnumerable<ItemAttribute>?>)` plus `CreateCompact(id, name, value)`. `Patches/ItemConstructorPatch` (base `Item` constructor postfix) calls the providers. Ids come from `Schema.ItemAttributeIds`, which the prepatcher adds to `EItemAttributeId`.

**Row tooltips:** pass `tooltip` to `CreateCompact`. The text shows on hovering the row. It's read when the row is shown and again whenever the row's value updates (`Patches/CompactAttributeTooltipPatch`).

**Row layout:** `Patches/CompactAttributeLayoutPatch` re-runs EFT's one/two-column check whenever a row's text is measured, so a long name or a value that grows while the window is open switches the grid to one column instead of overlapping.

**Localized text:**
- **Setup.** Embed `Locales/<lang>.json` (flat key → text) in the module's DLL. Use `<EmbeddedResource Include="…\Locales\*.json" LogicalName="Locales.%(Filename)%(Extension)" />`, then call `ItemStats.RealismLocales.AddEmbedded(typeof(MyPlugin).Assembly)` once in `Load`.
- **Languages to ship:** `en`, `ge`, `ru`, `ch`, `fr`, `es`, `po`, `it` (EFT language codes), each with every key in `en.json`. This is the supported set.
- **Rows.** Build them with `ItemAttributeRegistry.CreateLocalizedCompact(id, () => valueKey, () => tooltipKey)`. The name key is `ItemAttributeRegistry.LocaleKey(id)` (`EItemAttributeId/<Member>`).
- **Loading.** `Patches/LocaleUpdatePatch` adds missing keys to each EFT language after every locale load, from that language's file, else English. Server-sent keys win.
- **Aliases.** `RealismLocales.AddAlias(key, sourceKey)` gives a missing key another key's text in every language, for text that should read exactly like vanilla (e.g. a new type's label). No translation files needed.

**Row icons:** the module that owns a row calls `ItemAttributeRegistry.SetIcon(id, IconSource)` once, e.g. in `Load`. Sources:
- `IconSource.Vanilla(EItemAttributeId.SightingRange)`, or any other `GetAttributeIcon` key: effect, health factor or stimulator buff;
- `IconSource.Resource("characteristics/icons/Fold")`;
- `IconSource.Embedded(typeof(MyPlugin).Assembly, "balance.png")`, for a PNG embedded in the module's DLL (about 17×17 px).

`Patches/AttributeIconPatch` serves them on first display. A missing or failed icon shows none and logs one `Item attribute icon:` warning.

## Dependencies
- **External**: BepInEx 6 (IL2CPP), Harmony, `SPTushonka.Reflection` (patching, IL2CPP helpers), `SPTushonka.Common` (server requests)
- **Internal**: None (base library; provides infrastructure for all other mods)

## Plugin Loading
- RealismCommonLib MUST load before dependent mods (declare `[BepInDependency(RealismCommonLib.Plugin.MOD_GUID)]`)
- Plugin GUID: `"com.fontaine.spt-realism-common-lib"`
- Dependent mods reference `RealismCommonLib.dll` as a project reference

## Common Development Tasks for This Library
1. **Add new event**: Add `static event Action?` in an event class, add `internal static void Raise*()` calling `BaseEventHandler.RaiseEvent()`
2. **Add new patch**: Create class inheriting `ModulePatch`, implement `GetTargetMethod()`, add `[PatchPrefix]`/`[PatchPostfix]`, call `new MyPatch().Enable()` in `Plugin.EnablePatches()`
3. **Add new config**: Add `ConfigEntry<T>` in `PluginConfig.InitConfigBindings()`, access via `PluginConfig.Name.Value`
4. **Add new state**: Create `MonoBehaviour` in `StateControllers/InstanceState/`, add static reference in `Plugin.cs`, instantiate in `InitPlayerComponents()`
5. **Add float modifier**: Add `FloatMultiplierSet` to `StatModifiers` in `FloatHandlers.cs`; consumers use `Add()`/`Remove()`/`Apply()`
6. **Add bool gate**: Add `BoolGateSet` to `BoolHandlers` in `BoolHandlers.cs`; consumers use `Add()`/`Remove()`/`Evaluate()`
7. **Add pipeline**: Add typed pipeline instance to `Pipelines.cs`; patches query it before executing logic
