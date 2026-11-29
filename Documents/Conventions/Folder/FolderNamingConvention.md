# Folder Naming Convention

## 1. Purpose

This convention defines when to use singular and plural folder names in Flame Of The Lost. It applies to project-owned asset, script and documentation folders.

Folder names must describe what the folder represents, not how many files or subfolders it currently contains.

## 2. Naming Rules

| Folder purpose | Convention | Examples |
| --- | --- | --- |
| Asset collections | Plural | `Scripts`, `Prefabs`, `Animations`, `Sprites`, `TilePalettes` |
| Game entity collections and classifications | Plural | `Characters`, `Enemies`, `Allies`, `Neutrals`, `NPCs`, `Animals`, `Skirmishers`, `Territorials`, `Weapons` |
| Species, families and concrete types | Singular | `Goblin`, `Feralshroom`, `Cow`, `Sheep`, `Sword`, `Staff` |
| Individual entities and variants | Original name or singular form | `Player`, `SirAldric`, `Archer`, `Thief`, `Black` |
| Gameplay systems and architectural domains | Singular or natural noun form | `Character`, `Combat`, `Movement`, `Reward`, `Quest`, `Spawning` |
| Code implementation collections | Plural | `Behaviours`, `Categories`, `Entries`, `Contexts`, `Records`, `Interfaces`, `Utilities` |
| Actions and descriptive classifications | Natural form | `Attack`, `Dodge`, `Idle`, `Melee`, `Ranged`, `Shared`, `Generic` |
| Uncountable nouns | Unchanged | `Art`, `Data`, `Audio`, `Equipment`, `Terrain` |
| Abbreviations | Unchanged unless explicitly pluralised as a countable entity | `AI`, `UI`, `VFX`, `HUD`, `NPCs` |

Use PascalCase for project-owned folder names, without spaces, hyphens or unnecessary underscores. Preserve established acronym casing and Unity-required folder names such as `Resources` and `Editor`.

## 3. Asset Folders vs Script Folders

Asset folders generally group concrete assets, entities or entity classifications. Script folders generally describe the implementation of a system, entity type or architectural domain. Therefore, corresponding folders do not necessarily have identical names.

| Asset folder example | Script folder example |
| --- | --- |
| `Data/Characters/AI/Enemies/Skirmishers` | `Scripts/Gameplay/Character/AI/Enemy/Skirmisher` |
| `Prefabs/Characters/AI/Neutrals/Animals` | `Scripts/Gameplay/Character/AI/Neutral/Animal` |
| `Data/Inventory/Items/Weapons` | `Scripts/Gameplay/Inventory/Item` |
| `Data/Characters/NPCs/Quests` | `Scripts/Gameplay/Character/NPC/Shared/Quest` |

Within Scripts, use plural names for collections of implementation types, even when only one file currently exists (e.g. `Behaviours`, not `Behaviour`). Apply the collection rule to asset-oriented Editor tooling and groups of distinct UI implementations where appropriate.

## 4. Important Distinctions

### 4.1 Entity classification vs species or type

```text
Characters/
└── AI/
    ├── Enemies/
    │   └── Skirmishers/
    │       └── Goblin/
    │           ├── Archer/
    │           └── Thief/
    └── Neutrals/
        └── Animals/
            └── Cow/
                ├── Black/
                └── Cream/
```

`Skirmishers`, `Territorials` and `Animals` are entity classifications. `Goblin` and `Cow` identify particular species or families and remain singular even when they contain multiple variants. Likewise, use `Weapons/Sword`, not `Weapons/Swords`, when the latter folder represents the Sword weapon type.

### 4.2 System vs entity collection

Assets associated with a gameplay system retain the system name when the folder represents that system rather than a collection of entities.

- `Animations/VFX/Reward`: effects associated with the Character Reward system, not a collection of reward objects.
- `Data/Characters/Shared/Visual/Animation`: configuration data for the Animation subsystem, not a collection of animation clips.
- `Data/World/Environment/Interactables/Door/Doors`: `Door` is the system grouping; `Doors` is the collection of door entities.

## 5. Decision Process

1. Preserve any required Unity folder name or established external package naming.
2. Determine whether the folder represents a system, architectural domain, action, species, concrete type or specific entity. If so, use its singular or natural name.
3. If it instead represents a collection of assets, entities, broad entity classifications or implementation types, use the plural form.
4. Keep uncountable nouns, descriptive labels and abbreviations in their natural or established forms.
5. Apply the same naming to equivalent folder roles across the project, regardless of the number of files they contain.

When renaming Unity asset folders, preserve `.meta` files and GUIDs and update any affected string-based resource paths or custom tooling references.
