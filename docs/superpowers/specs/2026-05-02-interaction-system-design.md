# Interaction System Design

## Goal

Build a reusable first-person interaction layer for scene objects: doors, buttons, pickup items, hold interactions, prompt UI, and future custom behavior.

## Decisions

- `PlayerInteractor` depends on `IInteractionTarget`, not on concrete scene object classes.
- Scene-independent interaction data lives in `InteractableDefinition` ScriptableObject assets.
- Scene behavior stays local through replaceable `InteractionAction` components.
- No global event bus is used in the first version.
- Request data is explicit and narrow. `InteractionRequest` describes who is interacting, from where, with what target, and in which input phase. It does not carry services.

## Runtime Shape

`PlayerInteractor` reads the existing `Interact` input action, resolves a current target with a camera raycast plus optional focus point support, and drives begin, cancel, and perform calls on `IInteractionTarget`.

`Interactable` is the default `MonoBehaviour` target. It references an `InteractableDefinition`, tracks runtime consumed state, and executes local `InteractionAction` components on the same object or children.

`InteractionAction` is a replaceable base component. Concrete actions expose their dependencies in the inspector, for example target object, audio source, clip, animator, or trigger name.

## First Actions

- `PickupItemAction`: disables a scene object after interaction.
- `ToggleGameObjectAction`: toggles configured objects.
- `PlayAudioInteractionAction`: plays a configured clip through an `AudioSource`.
- `InvokeUnityEventAction`: calls inspector-configured UnityEvents for project-specific behavior.

## Testing

EditMode tests cover definition defaults, repeat/consumed behavior, local action dispatch, action filtering, request shape, focus point scoring, and target acquisition through the interface.
