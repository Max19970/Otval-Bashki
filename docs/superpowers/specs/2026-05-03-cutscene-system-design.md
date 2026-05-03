# Cutscene System Design

## Goal

Create a reusable cutscene system for the Unity project so gameplay code can play any authored cutscene at any time while player movement, camera look, and interaction input are blocked until the cutscene ends or is stopped.

## Context

The project already uses separate runtime modules for player movement, interaction, dialogue, events, and scene loading. Player movement, camera look, and interaction currently each acquire the same `Player` input action map through `InputActionMapLease`.

Unity Timeline is already available through `com.unity.timeline`, and Cinemachine is available for camera work. This makes Timeline plus `PlayableDirector` the best authoring format for cutscenes, with a small runtime layer around playback, locking, and lookup.

## Recommended Approach

Use Timeline as the primary cutscene authoring tool. Add a lightweight runtime module under `Assets/Cutscenes/Runtime` that can play a `PlayableDirector` directly or resolve one through a catalog entry.

The runtime system should not disable the shared `Player` action map directly. Several components can hold leases for that same map, so forcibly disabling the map would be brittle. Instead, gameplay components get explicit input-blocking APIs, and a central lock component coordinates those APIs while a cutscene is active.

## Runtime Components

`CutsceneDefinition` is a `ScriptableObject` that stores a stable `Id`, a `PlayableDirector` reference, and playback settings. The first version supports an overlap policy with two modes: reject while another cutscene is playing, or interrupt the current cutscene and replace it. The default is reject.

`CutsceneCatalog` is a `ScriptableObject` list of definitions. It validates duplicate ids in editor/runtime checks and lets the service resolve a cutscene by id.

`CutsceneService` is the main runtime API. It exposes `Play(CutsceneDefinition)`, `Play(string id)`, `StopCurrent()`, `IsPlaying`, and current-cutscene metadata. It starts the director, applies the gameplay lock, listens for director completion, publishes events, and restores gameplay control.

`PlayerControlLock` is the bridge to player-facing systems. It blocks `FirstPersonController`, `FirstPersonCameraController`, and `PlayerInteractor`, and clears planar player velocity when its `ClearPlanarVelocityOnLock` setting is enabled. It supports nested lock tokens so cutscenes and other temporary gameplay locks can share the same lock without accidentally restoring control too early.

`PlayCutsceneAction` is an `InteractionAction` that starts a configured cutscene. This lets interactables trigger cutscenes without knowing service internals.

`CutsceneStartedEvent` and `CutsceneEndedEvent` are published through the existing `GameEventBus` when available. They carry the cutscene id/definition and an end reason such as completed, stopped, interrupted, or failed.

## Player Blocking Contract

`FirstPersonController` gets a public input-blocked state. While blocked, it ignores movement, jump, crouch, and sprint input, clears queued jump state, and decelerates/holds planar movement according to the existing Rigidbody movement rules.

`FirstPersonCameraController` gets a public look-blocked state. While blocked, it ignores look input but can still update its camera target height and any non-input camera follow behavior needed by Timeline/Cinemachine.

`PlayerInteractor` gets a public interaction-blocked state. While blocked, it cancels active holds, clears the current target/prompt, removes the outline target, and ignores interact input.

The system avoids toggling whole GameObjects off so Timeline tracks, audio sources, cameras, and other components can still reference the player during a cutscene.

## Playback Behavior

Starting a valid cutscene locks player control, starts the associated `PlayableDirector`, and publishes a start event.

If no cutscene is playing, `Play` succeeds. If another cutscene is already playing, the service follows the new definition's overlap policy: reject the request, or interrupt the current cutscene and replace it. Interrupting publishes an end event for the previous cutscene with the interrupted reason before publishing the start event for the replacement.

When the director stops naturally, the service treats the cutscene as completed. When gameplay code calls `StopCurrent`, the service stops the director and reports a stopped end reason. In all end paths, the gameplay lock is released exactly once.

If a definition is missing, has an empty id, has no director, or references an invalid director, `Play` fails cleanly, logs a warning/error, does not lock the player, and publishes no start event.

## Data Flow

Interaction, quest, scene, or debug code calls `CutsceneService.Play("cutscene_id")` or `Play(definition)`.

The service resolves the definition through the catalog if needed, validates it, acquires a `PlayerControlLock` token, starts the director, and subscribes to director completion.

On completion or stop, the service unsubscribes from the director, releases the lock token, updates `IsPlaying`, and publishes the end event.

## Testing

Use EditMode tests for the deterministic parts:

- `CutsceneCatalog` resolves ids and rejects duplicates.
- `CutsceneService` rejects null or invalid definitions without locking.
- `CutsceneService` starts a valid director through an injectable playback adapter or test seam.
- overlapping play requests follow the configured interrupt/reject policy.
- stopping the current cutscene releases the gameplay lock exactly once.
- natural completion releases the gameplay lock exactly once and reports completed.
- `PlayerControlLock` supports nested tokens and only restores control after the last token is disposed.

Player component tests should cover the new blocked states:

- movement input is ignored and queued jumps are cleared while movement is blocked.
- look input is ignored while look is blocked.
- active interaction holds and prompts are cleared when interaction is blocked.

## Editor Setup

Create the module under `Assets/Cutscenes`.

Provide a default scene-level `CutsceneService` object with serialized references to a `CutsceneCatalog` and `PlayerControlLock`. The first version keeps service ownership explicit per scene and does not create a persistent global service.

Authors create a Timeline, bind tracks to cameras/actors/audio in the scene, assign it to a `PlayableDirector`, then reference that director from a `CutsceneDefinition` asset.

## Scope Boundaries

This design does not introduce a custom cutscene scripting language. Timeline owns authored camera, animation, audio, and activation tracks.

This design does not require changing scene loading. The first version plays cutscenes within the active scene and does not add scene transition behavior to cutscene definitions.

Dialogue integration is out of scope for the first version. The first version only guarantees that cutscenes can lock gameplay, play, stop, and restore control reliably.
