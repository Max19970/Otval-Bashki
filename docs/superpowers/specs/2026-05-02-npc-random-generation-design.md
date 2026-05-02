# NPC Random Generation Design

## Goal

Build a runtime NPC generation system that combines character heads and bodies of the same sex, exposes random NPC instances to other systems, and avoids expensive runtime instantiation during ordinary gameplay.

## Decisions

- NPC visual variants are generated as data first. A variant records sex, body prefab, head prefab, and stable indices.
- Real scene objects are pooled separately from the variant catalog.
- The default mode prewarms a configurable number of pooled NPC instances instead of instantiating every possible combination.
- A full "all variants" prewarm mode remains available for preview scenes, debugging, or very small part sets.
- Male parts only combine with male parts, and female parts only combine with female parts.
- Empty or incomplete part sets do not crash startup. The system logs a warning and skips that sex.

## Runtime Shape

`NpcPartCatalog` is a ScriptableObject asset that stores male bodies, male heads, female bodies, and female heads as prefab references.

`NpcVariantCatalogBuilder` creates lightweight `NpcVariantDefinition` entries from the catalog. For each sex, it creates the Cartesian product of valid bodies and heads. These entries are plain data and do not require scene objects.

`NpcPool` is the scene-facing MonoBehaviour service. On initialization, it builds the variant list, creates a hidden pool root, and prewarms according to the selected mode. Other systems rent NPCs from this pool and return them when no longer needed.

`NpcInstance` is attached to each pooled root. It tracks the currently applied variant, instantiated body, instantiated head, and active rented state. Applying a new variant clears old visual children and attaches the selected body and head prefabs under stable sockets/containers.

## Pool API

`NpcPool` exposes methods for gameplay systems:

- `GameObject RentRandom(NpcSex sex, Vector3 position, Quaternion rotation)`
- `GameObject RentVariant(NpcVariantDefinition variant, Vector3 position, Quaternion rotation)`
- `void Return(GameObject npc)`
- `IReadOnlyList<NpcVariantDefinition> Variants`

`NpcSex.Any` can be used by callers that do not care about sex. The pool only selects from valid generated variants.

## Prewarm Modes

- `PoolOnly`: build the complete variant catalog, then create `initialPoolSize` disabled NPC instances. Recommended default.
- `AllVariants`: build the complete variant catalog and create one disabled NPC instance per variant.
- `Lazy`: build the complete variant catalog and create NPC instances only when first requested.

When all pooled instances are rented, the pool can either grow on demand or return `null`, controlled by an inspector setting.

## Testing

EditMode tests cover variant generation, same-sex combination rules, empty catalog handling, random rent selection, return behavior, pool growth, and all-variants prewarm counts.
