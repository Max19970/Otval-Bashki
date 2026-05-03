# Cutscene System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Timeline-based cutscene runtime that can play any configured cutscene while blocking player movement, camera look, and interactions.

**Architecture:** Add an isolated `Otval.Cutscenes.Runtime` module with cutscene definitions, catalog lookup, service playback orchestration, gameplay lock tokens, and interaction integration. Modify the existing player and interaction components only to add explicit blocked-state APIs; do not disable shared input action maps.

**Tech Stack:** Unity 6000.4.0f1, C#, Unity Timeline `PlayableDirector`, Unity Test Framework EditMode tests, existing `GameEventBus`, existing Input System lease pattern.

---

## File Structure

- Create `Assets/Cutscenes/Runtime/Otval.Cutscenes.Runtime.asmdef`: runtime assembly referencing Player, Interaction, EventSystem, and Timeline modules.
- Create `Assets/Cutscenes/Runtime/CutsceneOverlapPolicy.cs`: enum for reject-or-interrupt behavior.
- Create `Assets/Cutscenes/Runtime/CutsceneEndReason.cs`: enum for completed, stopped, interrupted, and failed ends.
- Create `Assets/Cutscenes/Runtime/CutsceneDefinition.cs`: ScriptableObject data for id, director, and overlap policy.
- Create `Assets/Cutscenes/Runtime/CutsceneCatalog.cs`: ScriptableObject lookup by id with duplicate detection.
- Create `Assets/Cutscenes/Runtime/CutsceneEvents.cs`: `GameEventBus` payloads for started/ended events.
- Create `Assets/Cutscenes/Runtime/IPlayerControlLock.cs`: small lock abstraction for tests and service decoupling.
- Create `Assets/Cutscenes/Runtime/PlayerControlLock.cs`: MonoBehaviour token lock for player, camera, and interaction components.
- Create `Assets/Cutscenes/Runtime/CutsceneService.cs`: MonoBehaviour public API for play/stop and director lifecycle.
- Create `Assets/Cutscenes/Runtime/PlayCutsceneAction.cs`: `InteractionAction` bridge.
- Create `Assets/Cutscenes/Tests/EditMode/Otval.Cutscenes.Tests.asmdef`: EditMode tests.
- Create `Assets/Cutscenes/Tests/EditMode/CutsceneCatalogTests.cs`: catalog tests.
- Create `Assets/Cutscenes/Tests/EditMode/PlayerControlLockTests.cs`: nested lock tests.
- Create `Assets/Cutscenes/Tests/EditMode/CutsceneServiceTests.cs`: playback orchestration tests.
- Modify `Assets/Player/Runtime/FirstPersonController.cs`: add movement-blocked API and behavior.
- Modify `Assets/Player/Runtime/FirstPersonCameraController.cs`: add look-blocked API and behavior.
- Modify `Assets/Interaction/Runtime/PlayerInteractor.cs`: add interaction-blocked API and behavior.
- Modify existing Player and Interaction EditMode tests for blocked-state behavior.

---

### Task 1: Cutscene Data And Catalog

**Files:**
- Create: `Assets/Cutscenes/Runtime/Otval.Cutscenes.Runtime.asmdef`
- Create: `Assets/Cutscenes/Runtime/CutsceneOverlapPolicy.cs`
- Create: `Assets/Cutscenes/Runtime/CutsceneEndReason.cs`
- Create: `Assets/Cutscenes/Runtime/CutsceneDefinition.cs`
- Create: `Assets/Cutscenes/Runtime/CutsceneCatalog.cs`
- Create: `Assets/Cutscenes/Tests/EditMode/Otval.Cutscenes.Tests.asmdef`
- Create: `Assets/Cutscenes/Tests/EditMode/CutsceneCatalogTests.cs`

- [ ] **Step 1: Write failing catalog tests**

Add tests that create definitions in memory, set private serialized fields through reflection, and assert `TryGetDefinition("intro", out definition)` returns the expected definition while duplicate ids are reported by `HasDuplicateIds()`.

- [ ] **Step 2: Run catalog tests and verify RED**

Run Unity EditMode tests for `Otval.Cutscenes.Tests.CutsceneCatalogTests`.
Expected: compile failure because cutscene runtime types do not exist.

- [ ] **Step 3: Implement minimal data and catalog types**

Implement enums, definition properties, catalog lookup, id validation, and duplicate detection.

- [ ] **Step 4: Run catalog tests and verify GREEN**

Expected: catalog tests pass without console errors.

---

### Task 2: Player Control Lock

**Files:**
- Create: `Assets/Cutscenes/Runtime/IPlayerControlLock.cs`
- Create: `Assets/Cutscenes/Runtime/PlayerControlLock.cs`
- Modify: `Assets/Player/Runtime/FirstPersonController.cs`
- Modify: `Assets/Player/Runtime/FirstPersonCameraController.cs`
- Modify: `Assets/Interaction/Runtime/PlayerInteractor.cs`
- Modify: `Assets/Player/Tests/EditMode/FirstPersonCameraControllerTests.cs`
- Modify: `Assets/Interaction/Tests/EditMode/InteractionRequestTests.cs` or add a focused interactor test file

- [ ] **Step 1: Write failing lock and blocked-state tests**

Add tests for nested lock tokens keeping controls blocked until the last token is disposed. Add component tests asserting movement/look/interaction blocked flags can be applied and restored.

- [ ] **Step 2: Run tests and verify RED**

Expected: compile failures or assertion failures because blocked-state APIs do not exist.

- [ ] **Step 3: Implement minimal blocked-state APIs**

Add `SetInputBlocked(bool)`, `SetLookBlocked(bool)`, and `SetInteractionBlocked(bool)` methods with read-only state properties. Clear queued movement/jump/holds when blocked.

- [ ] **Step 4: Implement lock token behavior**

`PlayerControlLock.Acquire()` increments a lock count, applies blocked states on the first lock, and restores them only when the last token is disposed.

- [ ] **Step 5: Run tests and verify GREEN**

Expected: player, interaction, and cutscene lock tests pass.

---

### Task 3: Cutscene Service

**Files:**
- Create: `Assets/Cutscenes/Runtime/CutsceneEvents.cs`
- Create: `Assets/Cutscenes/Runtime/CutsceneService.cs`
- Create: `Assets/Cutscenes/Tests/EditMode/CutsceneServiceTests.cs`

- [ ] **Step 1: Write failing service tests**

Add tests for invalid definitions not locking, valid definitions acquiring a lock and playing a director, reject policy refusing overlap, interrupt policy ending the previous cutscene and starting the replacement, natural completion releasing the lock, and `StopCurrent()` releasing the lock once.

- [ ] **Step 2: Run service tests and verify RED**

Expected: compile failure because `CutsceneService` and events do not exist.

- [ ] **Step 3: Implement service playback**

Implement `Play(CutsceneDefinition)`, `Play(string id)`, `StopCurrent()`, director stopped handling, end reasons, lock acquisition, and event publication through `GameEventBus` when initialized.

- [ ] **Step 4: Run service tests and verify GREEN**

Expected: service tests pass.

---

### Task 4: Interaction Bridge And Final Verification

**Files:**
- Create: `Assets/Cutscenes/Runtime/PlayCutsceneAction.cs`
- Create or modify: `Assets/Cutscenes/Tests/EditMode/PlayCutsceneActionTests.cs`

- [ ] **Step 1: Write failing action tests**

Add tests for `CanExecute` rejecting already-played one-shot actions and `Execute` calling a configured service with the configured definition.

- [ ] **Step 2: Run action tests and verify RED**

Expected: compile failure because `PlayCutsceneAction` does not exist.

- [ ] **Step 3: Implement action bridge**

Implement serialized `CutsceneService`, `CutsceneDefinition`, and `oneShot`; resolve service with `FindFirstObjectByType<CutsceneService>()` when not assigned.

- [ ] **Step 4: Run focused tests and full relevant suite**

Run cutscene, player, and interaction EditMode tests. Then run a project compile/test command if available.

- [ ] **Step 5: Review diff**

Confirm the only unrelated pre-existing change remains the unstaged TextMesh Pro asset.

---

## Self-Review

Spec coverage: Timeline definitions, catalog lookup, service playback, overlap policies, events, player lock, interaction bridge, and tests are represented.

Placeholder scan: no `TBD` or open implementation slots remain.

Type consistency: public names match the design document and are reused consistently across tasks.
