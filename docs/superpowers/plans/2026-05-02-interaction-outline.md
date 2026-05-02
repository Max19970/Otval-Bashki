# Interaction Outline Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add animated morphological outlines for interactable targets selected by the player.

**Architecture:** The interaction layer selects an `IInteractionTarget`; a target-local `InteractionOutlineTarget` exposes renderers and visual settings; a URP renderer feature draws an active target mask and composites a fullscreen outline.

**Tech Stack:** Unity 6000.4, URP 17.4 RenderGraph renderer features, EditMode tests, HLSL shaders.

---

### Task 1: Target And Controller

**Files:**
- Create: `Assets/Interaction/Runtime/InteractionOutlineTarget.cs`
- Create: `Assets/Interaction/Runtime/InteractionOutlineController.cs`
- Modify: `Assets/Interaction/Runtime/PlayerInteractor.cs`
- Test: `Assets/Interaction/Tests/EditMode/InteractionOutlineTests.cs`

- [ ] Write tests for renderer collection, active target switching, fade stepping, and PlayerInteractor target-change notification path.
- [ ] Run tests and verify failure from missing types.
- [ ] Implement target/controller and player integration.
- [ ] Run tests and verify pass.

### Task 2: Shaders

**Files:**
- Create: `Assets/Interaction/Shaders/InteractionOutlineMask.shader`
- Create: `Assets/Interaction/Shaders/InteractionOutlineComposite.shader`
- Test: `Assets/Interaction/Tests/EditMode/InteractionOutlineShaderTests.cs`

- [ ] Write tests that `Shader.Find` can locate both shaders and that composite material exposes `_OutlineMask`, `_OutlineColor`, `_OutlineWidth`, `_OutlineIntensity`, `_PulseStrength`, and `_PulsePhase`.
- [ ] Run tests and verify failure from missing shaders.
- [ ] Implement shaders.
- [ ] Run tests and verify pass.

### Task 3: URP Renderer Feature

**Files:**
- Create: `Assets/Interaction/Runtime/InteractionOutlineRendererFeature.cs`
- Modify: `Assets/Interaction/Runtime/Interaction.Runtime.asmdef`

- [ ] Add URP/Core asmdef references.
- [ ] Implement RenderGraph mask pass and composite pass.
- [ ] Compile Unity and fix API mismatches.

### Task 4: Renderer Asset Wiring

**Files:**
- Modify: `Assets/Settings/PC_Renderer.asset`
- Modify: `Assets/Settings/Mobile_Renderer.asset`

- [ ] Add `InteractionOutlineRendererFeature` to PC and Mobile renderer assets through Unity editor APIs.
- [ ] Verify the feature appears on both renderer assets.

### Task 5: Verification

- [ ] Run Unity compile check and inspect console errors.
- [ ] Run `Otval.Interaction.Tests`.
- [ ] Run all EditMode tests.
