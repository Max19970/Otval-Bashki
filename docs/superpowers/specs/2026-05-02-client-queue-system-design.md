# Client Queue System Design

## Goal

Build a customer flow where NPC clients spawn behind the door, enter the building, queue at the cash register, reveal the requested item after player interaction, accept a matching held item by `ItemId`, and leave through the same door.

## Decisions

- Client NPCs are rented from the existing `NpcPool` and returned to it after they exit.
- Client behavior uses the local `StateMachine` implementation, moved into a runtime assembly so NPC gameplay code can reference it cleanly.
- The queue is capped at four clients. When all slots are occupied, the spawner waits instead of renting more NPCs.
- Item matching uses `PickupItemDefinition.ItemId`, not asset reference equality.
- Only the first client in the queue is interactable. Other clients wait until they shift forward.
- The first successful player interaction with a waiting client reveals the request bubble. A later interaction attempts delivery.

## Runtime Shape

`ClientQueueController` is the scene service. It references `NpcPool`, the spawn/door point, the exit point, four queue slot transforms, possible order definitions, and spawn timing. It rents clients only while the queue has free slots and registers each client into the next slot.

`ClientNpc` is attached to each rented NPC root. It implements `IInteractionTarget`, owns a state machine, tracks the requested `PickupItemDefinition`, manages the request bubble, and accepts delivery from the player's `HeldItemController`.

`ClientQueueEntry` is lightweight queue data used by `ClientQueueController` to track each active client and target slot. When the front client leaves, the queue compacts and clients receive updated slot targets.

The local state machine runs these states:

- `ClientEnterState`: move from spawn/door point to the assigned queue slot.
- `ClientWaitState`: wait in queue, expose interaction only when first.
- `ClientExitState`: move to the exit point and notify the controller for pool return.

Movement is transform-based so the feature works without requiring baked NavMesh data. Door opening is exposed through an optional `UnityEvent` or animator trigger on the controller so scene setup can hook the existing door object without coupling the client code to a concrete door script.

## Interaction Flow

When the player interacts with the front client for the first time, the client shows a world-space bubble object. The bubble displays the requested item sprite if configured; otherwise it can show the requested held item prefab as a fallback scene visual.

When the player interacts again, the client resolves `HeldItemController` from the actor, compares `CurrentDefinition.ItemId` with the requested item id, and rejects the interaction if the ids do not match. If they match, the client clears the player's held item, places the accepted item visual into the NPC hand socket, hides the bubble, and exits.

## Testing

EditMode tests cover queue capacity, no spawning when full, queue compaction, first-client-only interaction, request reveal, wrong item rejection, correct item acceptance by `ItemId`, player hand clearing, and NPC pool return after exit.
