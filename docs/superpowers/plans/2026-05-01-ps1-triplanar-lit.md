# PS1 Triplanar Lit Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a reusable URP triplanar Lit shader with optional Retro PS1 styling controls.

**Architecture:** Add one focused shader asset that owns projection, material sampling, URP lighting, and PS1 global integration. Add one EditMode test file that verifies discoverability and the material-facing API, plus one example material and README note. Use `_PS1FogMultiplier` for local fog amount so the shader can still read the global `_PS1FogStrength`. Gate texture wobble with `_PS1TextureWobbleEnabled` and expose `_TriplanarFilterStrength` so point/no-mipmap textures remain stable at grazing angles.

**Tech Stack:** Unity 6000.4.0f1, URP 17.4, HLSL ShaderLab, NUnit EditMode tests.

---

### Task 1: Shader API Test

**Files:**
- Create: `Assets/RetroPS1/Tests/EditMode/PS1TriplanarLitShaderTests.cs`

- [ ] Add tests for `Shader.Find("Otval/Retro PS1/Triplanar Lit")` and required properties.
- [ ] Run the EditMode test and confirm it fails before the shader exists.

### Task 2: Triplanar Lit Shader

**Files:**
- Create: `Assets/RetroPS1/Shaders/PS1TriplanarLit.shader`

- [ ] Implement world-space triplanar sampling for base, normal, MOS, and emission maps.
- [ ] Implement URP forward lighting with main light, additional lights, baked GI, shadows, and fog.
- [ ] Integrate existing `_PS1*` global geometry, texture wobble, and fog controls through local material multipliers.

### Task 3: Example Material And Docs

**Files:**
- Create: `Assets/RetroPS1/Materials/M_PS1TriplanarLit.mat`
- Modify: `Assets/RetroPS1/README.md`

- [ ] Create an example material using the new shader and existing PS1 texture assets.
- [ ] Document when to use the shader and what the key controls do.

### Task 4: Verification

**Files:**
- Read: Unity console

- [ ] Run the targeted EditMode test.
- [ ] Check Unity console for shader compilation/import errors.
