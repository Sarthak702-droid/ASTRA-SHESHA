# AGENTS.md — ASTRA-SHESHA: *The Unrecalled*

**Tagline:** *The heroes died. Their weapons didn't.*

This file is the **Single Source of Truth** for all code, 3D/2D assets, shaders, narrative scripts, and MCP tool calls inside this repository. Read this file and [`data/astra_registry.json`](data/astra_registry.json) before modifying or generating any asset, scene, or mechanic.

---

## 1. Engine & Architecture Stack

| Layer | Technology | Path |
| :--- | :--- | :--- |
| **Game Engine** | Godot 4.8 (.NET / C#) | `project.godot`, `scenes/`, `src/` |
| **Simulation Kernel** | Rust (`cdylib` + `gdext` / `godot` crate) | `rust/astra_core/` |
| **Narrative Engine** | Ink (`.ink` compiled via `inklecate`) | `narrative/` |
| **Unit Tests** | `dotnet test` (xUnit) & `cargo test` | `tests/AstraShesha.Tests/`, `rust/astra_core/` |
| **3D Pipeline** | Blender 5.2 LTS -> `.glb` (glTF 2.0) | `tools/blender/`, `assets/models/` |
| **Shaders & VFX** | Godot 4 `GDShader` (4-layer Divyastra recipe) | `shaders/` |
| **Lore & Rules** | Markdown Story Bible + JSON Counter Matrix | `lore/`, `data/astra_registry.json` |

### Strict Separation of Concerns
- **Combat & Simulation:** 100% deterministic, zero-latency offline code in C# + Rust. Never call remote LLMs inside the combat loop.
- **Build-Time AI (MCPs):** Only used during development (`godot-ai`, `game-asset-mcp`, `mcp-for-blender`, `context7`). Keep 2–3 active at a time.
- **Optional Runtime Gemini API:** Asynchronous only (between chapters) for poetic *Tamra-Patra* ledger entries.

---

## 2. C# Namespace & Coding Conventions

- Root namespace: `AstraShesha`
- `AstraShesha.Core` — Engine-agnostic pure C# logic (must compile & pass `dotnet test` WITHOUT Godot runtime!):
  - `AstraRegistry`, `InputRingBuffer`, `MantraTrie`, `PlayerHsm`, `NarayanastraSystem`, `WorldStabilitySystem`, `BossUtilityAi`, `AyudhaController`, `EventBus`, `StoryState`
- `AstraShesha.Game` — Godot 4 `Node` / `Node3D` scripts bridging input, rendering, HUD, shaders, and the Rust `AstraPhysicsBridge`.
- Never use raw magic numbers for Astra IDs, mantra sequences, Tapasya costs, or counters — always read from `data/astra_registry.json`.

---

## 3. Rust FFI / GDExtension Structs (`rust/astra_core/`)

- Pure simulation modules (unit-testable with `cargo test`):
  - `projectile_sim.rs` — SoA (`pos_x`, `pos_y`, `vel_x`, `vel_y`, `active`, `hostility_scale`) with Semi-Implicit Euler integration for 10,000+ *Narayanastra* arrows.
  - `spatial_hash.rs` — 2D Spatial Hash Grid (`floor(x / cell_size)`) for near-$O(N)$ collision detection.
  - `vector_field.rs` — *Vayavyastra* radial/curl wind force field $\vec{F}_{\text{wind}}(x, y)$.
  - `cellular_automata.rs` — 2D `(fire, water, steam)` grid for *Agneyastra* vs. *Varunastra* clashes.
  - `verlet_rope.rs` — *Varuna's Pasha* constraint chain ($\|\vec{p}_{i+1} - \vec{p}_i\| = L_0$).
  - `chakra_homing.rs` — *Sudarshana Chakra* cubic Bézier + dot-product clamped steering.
  - `ghanta_shockwave.rs` — *Airavata's Ghanta* radial wave impulse ($R(t) = c_{\text{sound}} \cdot t$).
- `lib.rs` exposes `AstraPhysicsBridge` (`#[derive(GodotClass)]` behind `gdext` feature so `cargo test` runs cleanly with zero Godot dependency, and `--features godot-ext` compiles the `.so` GDExtension).

---

## 4. Visual Style Guide & Color Palette (Locked)

- **Style:** Stylized low-poly / cel-shaded Indian mythology (*Hades* / *Tunic* / *Risk of Rain 2* inspired). No noisy photorealism.
- **Poly Budgets:**
  - Heroes & Bosses: `8,000 – 15,000` triangles
  - Weapons (*Astras* / *Ayudhas*) & Props: `1,000 – 4,000` triangles
- **Godot Materials:** `StandardMaterial3D` with `Diffuse Mode = Toon`, `Specular Mode = Toon`, optional `shaders/toon_outline.gdshader`.
- **Post-Processing:** ACES Filmic Tonemapping, HDR Glow/Bloom threshold `> 1.0` (only emissive Astras/glyphs bloom), Volumetric Fog.

### Locked Hex Palette
| Token | Hex | Usage |
| :--- | :--- | :--- |
| `CopperFlame` | `#C85A2B` | *Agneyastra*, Kalinga sky, *Tamra-Patra* armguard |
| `MoltenGold` | `#F4B942` | *Narayanastra*, *Sudarshana Chakra*, sacred Sanskrit glyphs |
| `VarunaDeep` | `#1C5D7A` | *Varunastra*, flooded stepwell water |
| `VayuMist` | `#8FC4C9` | *Vayavyastra*, steam clouds, wind trails |
| `ShaktiCrimson` | `#A81E2C` | *Maa Durga's* aura, hibiscus/lotus accents, *Raktabija* echo |
| `AshBone` | `#D7CEC1` | Vitrified ash plains, sandstone temple ruins |
| `AbyssCharcoal` | `#161419` | Shadows, volcanic riverbed glass, UI backdrop |
| `LotusWhite` | `#FFF6E5` | White-hot Astra cores, *Shunya* secret ending petals |

---

## 5. Input Mapping (Canonical)

| Input | Action Name | Behavior |
| :--- | :--- | :--- |
| `W A S D` | `move_*` | Normalized velocity with accel/friction |
| `Space` | `dash` | Dodge impulse + i-frames via HSM |
| `1 2 3 4` | `mantra_1..4` | Push syllable (`Agni`, `Varuna`, `Vayu`, `Akasha`) into Ring Buffer + Trie |
| `Left Click` | `invoke_astra` | Pop matched Astra from Trie, check Tapasya/Dharma, cast |
| `Q` / `E` | `ayudha_prev` / `ayudha_next` | Cycle Maa Durga's Shakti Ayudha wheel |
| `Right Click` | `use_ayudha` | Trigger active Shakti Ayudha |
| `R` | `samhara_recall` | Broadcast `RecallCommand` to cancel active Mahastras |
| `X` | `sheathe_bow` | Enter `State.Surrender` (zero hostility — counters *Narayanastra*) |
| `Tab` | `ledger_toggle` | Toggle *Tamra-Patra* ledger & Ink lore view |

---

## 6. Key Files
- [`data/astra_registry.json`](data/astra_registry.json) — Single source of truth for Astras, mantras, Ayudhas & counter matrix
- [`lore/story_bible.md`](lore/story_bible.md) — Cast, 5-chapter arc, 3 endings, tone
- [`lore/astras.md`](lore/astras.md) — 3-tier Astra-Mandala & Maa Durga's Ayudhas
- [`lore/world_rules.md`](lore/world_rules.md) — Samhara, Narayanastra, Raktabija, World Stability laws
- [`narrative/main.ink`](narrative/main.ink) — Branching Ink script tracking Dharma, ShaktiAwakened & endings
