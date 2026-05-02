# Scene Loading System Design

## Goal

Create a reusable scene transition system for the Unity project so any scene can transition to any other scene through a dedicated loading screen while the destination scene loads asynchronously.

## Context

The project currently has `Assets/Scenes/Menu.unity` and `Assets/Scenes/Main.unity`, but `ProjectSettings/EditorBuildSettings.asset` only includes `Assets/Scenes/SampleScene.unity`. The menu scene already contains a `PlayButton`, but the button has no persistent click handler. There is no existing runtime scene transition code.

## Recommended Approach

Use a small runtime module under `Assets/SceneLoading/Runtime` with a static transition service and a dedicated `Assets/Scenes/Loading.unity` scene.

Any source scene calls `SceneTransitionService.LoadScene("TargetScene")`. The service stores a pending transition request, loads the configured loading scene, and lets `LoadingSceneController` load the final destination asynchronously. This keeps callers simple and makes future `Main -> LevelA -> LevelB` transitions use the same API as `Menu -> Main`.

## Runtime Components

`SceneTransitionRequest` is a small value object that stores the target scene name, loading scene name, minimum loading screen duration, and async activation behavior.

`SceneTransitionService` is the public API. It validates requests, rejects overlapping transitions, stores the pending request, and calls `SceneManager.LoadScene` for the loading scene. The service exposes test hooks for replacing the scene loader and resetting static state in EditMode tests.

`LoadingSceneController` is placed in the loading scene. It reads the pending request, starts `LoadSceneAsync` for the target scene, reports normalized progress, waits for the minimum loading screen duration, then allows scene activation.

`LoadingScreenView` owns the loading scene UI and updates a `Slider` plus optional label text. It is intentionally visual-only and contains no scene loading decisions.

`SceneTransitionButton` is a tiny component for menu and future level-select buttons. It has a serialized target scene name and calls the service from a Unity button event.

## Scenes And Build Settings

Add `Assets/Scenes/Loading.unity`.

Update build settings to include:

- `Assets/Scenes/Menu.unity`
- `Assets/Scenes/Loading.unity`
- `Assets/Scenes/Main.unity`

`SampleScene` can remain in the project, but it should not be the only enabled build scene after this feature.

## Error Handling

Empty target scene names are rejected before loading starts. Duplicate transition attempts are rejected while a transition is already pending. If the loading scene opens without a pending request, the controller logs a warning and optionally falls back to a configured scene, defaulting to `Menu`.

## Testing

Use EditMode tests for the pure transition behavior:

- default request values;
- invalid target names;
- service stores the target and loads the loading scene;
- service rejects overlapping transitions;
- loading progress normalizes Unity async progress from `0..0.9` to `0..1`;
- activation waits for both progress completion and minimum duration.

Scene YAML and button wiring are verified through Unity compilation and targeted scene/build-setting checks.
