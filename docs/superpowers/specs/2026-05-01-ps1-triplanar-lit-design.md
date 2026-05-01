# PS1 Triplanar Lit Shader Design

## Goal

Create a reusable URP 17 triplanar material shader for world-space texturing that can act as a clean Lit material or participate in the project's existing Retro PS1 global style controls.

## Design

The shader will live at `Assets/RetroPS1/Shaders/PS1TriplanarLit.shader` and expose the menu path `Otval/Retro PS1/Triplanar Lit`. It will use world-space triplanar projection, blend axes from the world normal, and expose material controls for scale, blend sharpness, footprint filter strength, projection offset, base color, normal strength, metallic, smoothness, occlusion, emission, PS1 geometry amount, PS1 texture wobble enable/amount, and PS1 fog multiplier.

Lighting will use URP forward rendering with main light, additional lights, baked GI, fog, shadow coordinates, and the same global `_PS1*` values already driven by `PS1StyleController`. Local PS1 multipliers let a material remain clean Lit or become more retro without adding new runtime scripts. The local fog control is named `_PS1FogMultiplier` to avoid colliding with the global `_PS1FogStrength`. Texture wobble is gated by `_PS1TextureWobbleEnabled` and opt-in by default because triplanar projection over point/no-mipmap textures aliases strongly at grazing angles when animated.

## Files

- Create `Assets/RetroPS1/Shaders/PS1TriplanarLit.shader`.
- Create `Assets/RetroPS1/Materials/M_PS1TriplanarLit.mat`.
- Create `Assets/RetroPS1/Tests/EditMode/PS1TriplanarLitShaderTests.cs`.
- Modify `Assets/RetroPS1/README.md`.

## Verification

EditMode tests will assert the shader exists, compiles enough for `Shader.Find`, and exposes the expected public properties. Unity console errors after import are treated as failures.
