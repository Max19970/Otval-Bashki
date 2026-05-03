# Scene Loading System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a reusable Unity scene transition system that routes any source scene through a loading screen before asynchronously activating the target scene.

**Architecture:** Add an isolated `Otval.SceneLoading.Runtime` module. Callers use `SceneTransitionService`, the loading scene uses `LoadingSceneController`, and UI buttons use `SceneTransitionButton`.

**Tech Stack:** Unity 6000.4.0f1, C#, Unity Test Framework EditMode tests, uGUI `Canvas`, `Slider`, and TextMesh Pro.

---

## File Structure

- Create `Assets/SceneLoading/Runtime/SceneTransitionRequest.cs`: immutable transition request defaults and validation helpers.
- Create `Assets/SceneLoading/Runtime/SceneTransitionService.cs`: static public API and test seam for loading the loading scene.
- Create `Assets/SceneLoading/Runtime/LoadingSceneController.cs`: MonoBehaviour that consumes the pending request and runs the async target scene load.
- Create `Assets/SceneLoading/Runtime/LoadingScreenView.cs`: visual UI adapter for progress and status text.
- Create `Assets/SceneLoading/Runtime/SceneTransitionButton.cs`: serialized button bridge for `Button.onClick`.
- Create `Assets/SceneLoading/Runtime/Otval.SceneLoading.Runtime.asmdef`.
- Create `Assets/SceneLoading/Tests/EditMode/SceneLoading.Tests.asmdef`.
- Create `Assets/SceneLoading/Tests/EditMode/SceneTransitionRequestTests.cs`.
- Create `Assets/SceneLoading/Tests/EditMode/SceneTransitionServiceTests.cs`.
- Create `Assets/SceneLoading/Tests/EditMode/LoadingSceneControllerTests.cs`.
- Create `Assets/Scenes/Loading.unity`.
- Modify `Assets/Scenes/Menu.unity` to route `PlayButton` to `Main` through the service.
- Modify `ProjectSettings/EditorBuildSettings.asset` to include `Menu`, `Loading`, and `Main`.

---

### Task 1: Request Defaults And Validation

**Files:**
- Create: `Assets/SceneLoading/Runtime/Otval.SceneLoading.Runtime.asmdef`
- Create: `Assets/SceneLoading/Runtime/SceneTransitionRequest.cs`
- Create: `Assets/SceneLoading/Tests/EditMode/SceneLoading.Tests.asmdef`
- Create: `Assets/SceneLoading/Tests/EditMode/SceneTransitionRequestTests.cs`

- [ ] **Step 1: Write failing request tests**

Expected tests:

```csharp
[Test]
public void CreateUsesLoadingSceneAndMinimumDurationDefaults()
{
    var request = SceneTransitionRequest.Create("Main");
    Assert.That(request.TargetSceneName, Is.EqualTo("Main"));
    Assert.That(request.LoadingSceneName, Is.EqualTo("Loading"));
    Assert.That(request.MinimumLoadingSeconds, Is.EqualTo(0.35f));
    Assert.That(request.AllowSceneActivation, Is.True);
}

[Test]
public void CreateRejectsBlankTargetSceneName()
{
    Assert.Throws<ArgumentException>(() => SceneTransitionRequest.Create(" "));
}
```

- [ ] **Step 2: Run request tests and verify RED**

Run: Unity EditMode tests for `Otval.SceneLoading.Tests.SceneTransitionRequestTests`.
Expected: compile/test failure because `SceneTransitionRequest` does not exist.

- [ ] **Step 3: Implement minimal request type**

Implement `SceneTransitionRequest.Create(...)` with default loading scene `Loading`, default minimum duration `0.35f`, and blank target validation.

- [ ] **Step 4: Run request tests and verify GREEN**

Expected: request tests pass without console errors.

---

### Task 2: Transition Service

**Files:**
- Create: `Assets/SceneLoading/Runtime/SceneTransitionService.cs`
- Create: `Assets/SceneLoading/Tests/EditMode/SceneTransitionServiceTests.cs`

- [ ] **Step 1: Write failing service tests**

Expected tests:

```csharp
[Test]
public void LoadSceneStoresPendingRequestAndLoadsLoadingScene()
{
    string loadedScene = null;
    SceneTransitionService.SetSceneLoaderForTests(name => loadedScene = name);

    var started = SceneTransitionService.LoadScene("Main");

    Assert.That(started, Is.True);
    Assert.That(loadedScene, Is.EqualTo("Loading"));
    Assert.That(SceneTransitionService.TryConsumePendingRequest(out var request), Is.True);
    Assert.That(request.TargetSceneName, Is.EqualTo("Main"));
}

[Test]
public void LoadSceneRejectsOverlappingTransition()
{
    SceneTransitionService.SetSceneLoaderForTests(_ => { });

    Assert.That(SceneTransitionService.LoadScene("Main"), Is.True);
    Assert.That(SceneTransitionService.LoadScene("Level02"), Is.False);
}
```

- [ ] **Step 2: Run service tests and verify RED**

Expected: compile/test failure because `SceneTransitionService` does not exist.

- [ ] **Step 3: Implement service**

Implement static pending request storage, `LoadScene(string)`, `LoadScene(SceneTransitionRequest)`, `TryConsumePendingRequest(out SceneTransitionRequest)`, `ResetForTests()`, and `SetSceneLoaderForTests(Action<string>)`.

- [ ] **Step 4: Run service tests and verify GREEN**

Expected: service tests pass.

---

### Task 3: Loading Controller Progress And Activation

**Files:**
- Create: `Assets/SceneLoading/Runtime/LoadingSceneController.cs`
- Create: `Assets/SceneLoading/Runtime/LoadingScreenView.cs`
- Create: `Assets/SceneLoading/Tests/EditMode/LoadingSceneControllerTests.cs`

- [ ] **Step 1: Write failing controller tests**

Expected tests:

```csharp
[Test]
public void NormalizeProgressMapsAsyncProgressToFullRange()
{
    Assert.That(LoadingSceneController.NormalizeProgress(0f), Is.EqualTo(0f));
    Assert.That(LoadingSceneController.NormalizeProgress(0.45f), Is.EqualTo(0.5f).Within(0.001f));
    Assert.That(LoadingSceneController.NormalizeProgress(0.9f), Is.EqualTo(1f));
}

[Test]
public void CanActivateWhenProgressCompleteAndMinimumDurationElapsed()
{
    Assert.That(LoadingSceneController.CanActivate(0.89f, 10f, 0.35f), Is.False);
    Assert.That(LoadingSceneController.CanActivate(0.9f, 0.1f, 0.35f), Is.False);
    Assert.That(LoadingSceneController.CanActivate(0.9f, 0.35f, 0.35f), Is.True);
}
```

- [ ] **Step 2: Run controller tests and verify RED**

Expected: compile/test failure because `LoadingSceneController` does not exist.

- [ ] **Step 3: Implement controller helpers and runtime coroutine**

Implement `NormalizeProgress`, `CanActivate`, a coroutine that loads the target scene with `SceneManager.LoadSceneAsync`, sets `allowSceneActivation = false`, updates `LoadingScreenView`, and activates when ready.

- [ ] **Step 4: Run controller tests and verify GREEN**

Expected: controller tests pass.

---

### Task 4: Button Bridge And Scene Wiring

**Files:**
- Create: `Assets/SceneLoading/Runtime/SceneTransitionButton.cs`
- Modify: `Assets/Scenes/Menu.unity`
- Create: `Assets/Scenes/Loading.unity`
- Modify: `ProjectSettings/EditorBuildSettings.asset`

- [ ] **Step 1: Add button bridge**

Create `SceneTransitionButton` with serialized `targetSceneName`, `loadingSceneName`, and `minimumLoadingSeconds`, plus public `LoadTargetScene()`.

- [ ] **Step 2: Create loading scene**

Create a simple loading scene with camera, canvas, title text, and progress slider. Attach `LoadingSceneController` and `LoadingScreenView`.

- [ ] **Step 3: Wire menu play button**

Attach `SceneTransitionButton` to `PlayButton`, set target to `Main`, and connect `Button.onClick` to `LoadTargetScene`.

- [ ] **Step 4: Update build settings**

Include `Assets/Scenes/Menu.unity`, `Assets/Scenes/Loading.unity`, and `Assets/Scenes/Main.unity`.

- [ ] **Step 5: Verify in Unity**

Run SceneLoading EditMode tests and inspect console errors. Confirm the loading scene and menu button serialize correctly.

---

## Self-Review

Spec coverage: all runtime components, scene/build settings, error handling, and tests from the design are represented by tasks.

Placeholder scan: no `TBD`, `TODO`, or deferred implementation language remains.

Type consistency: all planned public names match the design document.
