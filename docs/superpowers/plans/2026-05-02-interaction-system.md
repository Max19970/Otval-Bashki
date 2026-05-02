# Interaction System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a reusable first-person interaction runtime with ScriptableObject definitions, interface-based targets, local actions, pickup support, hold support, and prompt data.

**Architecture:** `PlayerInteractor` finds an `IInteractionTarget` and sends explicit `InteractionRequest` values. `Interactable` combines an `InteractableDefinition` asset with local `InteractionAction` components. No global event bus is used.

**Tech Stack:** Unity 6000.4, Input System, EditMode tests, C# asmdefs.

---

### Task 1: Interaction Runtime Contracts

**Files:**
- Create: `Assets/Interaction/Runtime/Interaction.Runtime.asmdef`
- Create: `Assets/Interaction/Runtime/IInteractionTarget.cs`
- Create: `Assets/Interaction/Runtime/InteractionRequest.cs`
- Create: `Assets/Interaction/Runtime/InteractionPrompt.cs`
- Create: `Assets/Interaction/Runtime/InteractionMode.cs`
- Test: `Assets/Interaction/Tests/EditMode/InteractionRequestTests.cs`

- [ ] Write tests for request and prompt values.
- [ ] Run EditMode tests and verify they fail because runtime types do not exist.
- [ ] Add minimal runtime contracts.
- [ ] Run EditMode tests and verify they pass.

### Task 2: Definition And Interactable

**Files:**
- Create: `Assets/Interaction/Runtime/InteractableDefinition.cs`
- Create: `Assets/Interaction/Runtime/Interactable.cs`
- Create: `Assets/Interaction/Runtime/InteractionAction.cs`
- Test: `Assets/Interaction/Tests/EditMode/InteractableTests.cs`

- [ ] Write tests for definition fallback, repeat behavior, consumed behavior, and local action execution.
- [ ] Run tests and verify failure.
- [ ] Implement definition, target, and action base classes.
- [ ] Run tests and verify pass.

### Task 3: Target Finding And Player Driver

**Files:**
- Create: `Assets/Interaction/Runtime/InteractionFocusPoint.cs`
- Create: `Assets/Interaction/Runtime/InteractionTargetResolver.cs`
- Create: `Assets/Interaction/Runtime/PlayerInteractor.cs`
- Test: `Assets/Interaction/Tests/EditMode/InteractionTargetResolverTests.cs`

- [ ] Write tests for raycast target selection through `IInteractionTarget`, collider-parent lookup, distance limits, and focus point scoring.
- [ ] Run tests and verify failure.
- [ ] Implement resolver and player driver.
- [ ] Run tests and verify pass.

### Task 4: Built-In Actions

**Files:**
- Create: `Assets/Interaction/Runtime/PickupItemAction.cs`
- Create: `Assets/Interaction/Runtime/ToggleGameObjectAction.cs`
- Create: `Assets/Interaction/Runtime/PlayAudioInteractionAction.cs`
- Create: `Assets/Interaction/Runtime/InvokeUnityEventAction.cs`
- Test: `Assets/Interaction/Tests/EditMode/InteractionActionTests.cs`

- [ ] Write tests for pickup disabling, toggling, and UnityEvent invocation.
- [ ] Run tests and verify failure.
- [ ] Implement built-in local actions.
- [ ] Run tests and verify pass.

### Task 5: Prefab Wiring And Verification

**Files:**
- Modify: `Assets/Player/Prefabs/FirstPersonPlayer.prefab`

- [ ] Add `PlayerInteractor` to the player prefab.
- [ ] Run Unity compile check through MCP console.
- [ ] Run Interaction EditMode tests.
- [ ] Run existing Player EditMode tests.
