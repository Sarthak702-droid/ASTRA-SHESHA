<p align="center">
  <img src="assets/branding/astra-shesha-logo-brahmastra.svg" alt="ASTRA-SHESHA: The Unrecalled" width="420" />
</p>

# ASTRA-SHESHA: *The Unrecalled*

**Tagline:** *The heroes died. Their weapons didn't.*

A stylized 3D Indian mythology action game built with **Godot 4.8 (.NET / C#)**, a **Rust (`gdext`) simulation kernel**, **Ink branching narrative**, and **Blender 5.2 LTS** procedural assets.

---

## Project Layout

- [`AGENTS.md`](AGENTS.md) — Single Source of Truth (architecture, palette, InputMap, rules)
- [`assets/branding/astra-shesha-logo-brahmastra.svg`](assets/branding/astra-shesha-logo-brahmastra.svg) — Official Brahmastra emblem logo ([`icon.svg`](icon.svg) is the square Godot app icon variant)
- [`data/astra_registry.json`](data/astra_registry.json) — 3-tier Astra-Mandala & Maa Durga's 7 Shakti Ayudhas counter matrix
- [`lore/`](lore/) — Story Bible, Astras, and World Rules
- [`narrative/main.ink`](narrative/main.ink) — Full 5-chapter Ink branching script + 3 endings (compiled to `main.ink.json` via `inklecate`)
- [`src/Core/`](src/Core/) — Pure C# deterministic systems (Ring Buffer, Mantra Trie, HSM, EventBus, Narayanastra, World Stability, Boss Utility AI, Ayudha Controller, Story State)
- [`src/Game/`](src/Game/) — Godot 4 `MainArenaController.cs`
- [`scenes/main.tscn`](scenes/main.tscn) — Playable 3D arena with ACES Filmic tonemapping, HDR glow threshold `1.0`, volumetric fog, and HUD logo
- [`shaders/`](shaders/) — Divyastra core emissive, ribbon trail, and toon outline `GDShader` files
- [`rust/astra_core/`](rust/astra_core/) — SoA projectile sim (10,000+ arrows), Spatial Hash Grid, Wind Vector Field, Fire/Water/Steam Cellular Automata, Verlet Rope, Bézier Homing, Ghanta Shockwave
- [`tests/AstraShesha.Tests/`](tests/AstraShesha.Tests/) — xUnit unit tests for C# core systems
- [`tools/blender/build_astras.py`](tools/blender/build_astras.py) — Headless Blender 5.2 script exporting `trishula.glb`, `sudarshana_chakra.glb`, `ghanta.glb`, `tamra_patra.glb`, and `temple_pillar.glb`
- [`addons/godot_ai/`](addons/godot_ai/) — `hi-godot/godot-ai` editor plugin
- [`.mcp.json`](.mcp.json) — Lean MCP configuration (`godot-ai`, `game-asset-mcp`, `blender-mcp`, `context7`)

---

## Quick Commands

```bash
# Run Rust simulation tests
cargo test --manifest-path rust/astra_core/Cargo.toml

# Run C# unit tests
dotnet test tests/AstraShesha.Tests/AstraShesha.Tests.csproj

# Compile Ink narrative to JSON
inklecate -o narrative/main.ink.json narrative/main.ink

# Generate 3D low-poly .glb assets via Blender 5.2 headless
blender --background --python tools/blender/build_astras.py -- --out assets/models

# Open the project in Godot 4.8 (.NET)
godot4 --path . --editor
```
