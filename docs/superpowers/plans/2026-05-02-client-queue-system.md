# Client Queue System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a pooled NPC client system with a four-person register queue, request bubbles, and `ItemId`-based delivery interactions.

**Architecture:** Create a runtime state machine assembly, then add focused NPC client components in `Otval.NPC.Runtime`. `ClientQueueController` owns spawning and queue slots; `ClientNpc` owns per-client state and interaction behavior; state classes wrap movement and exit behavior through the local `StateMachine`.

**Tech Stack:** Unity C#, EditMode NUnit tests, existing `Otval.NPC.Runtime`, `Otval.Interaction.Runtime`, and local `StateMachine`.

---

### Task 1: State Machine Runtime Assembly

**Files:**
- Create: `Assets/StateMachine/StateMachine.Runtime.asmdef`
- Modify: `Assets/StateMachine/IState.cs`
- Modify: `Assets/StateMachine/IPredicate.cs`
- Modify: `Assets/StateMachine/FuncPredicate.cs`
- Modify: `Assets/StateMachine/ITransition.cs`
- Modify: `Assets/StateMachine/Transition.cs`
- Modify: `Assets/StateMachine/StateMachine.cs`
- Modify: `Assets/NPC/Runtime/NPC.Runtime.asmdef`
- Test: `Assets/NPC/Tests/EditMode/NPC.Tests.asmdef`

- [ ] Write a failing compile-level test by referencing `StateMachine` from a new NPC client test.
- [ ] Run the NPC EditMode tests and confirm compilation fails because `Otval.NPC.Runtime` cannot reference the default-assembly `StateMachine`.
- [ ] Add `Otval.StateMachine` namespace and `Otval.StateMachine.Runtime` asmdef.
- [ ] Add `Otval.StateMachine.Runtime` and `Otval.Interaction.Runtime` references to `Otval.NPC.Runtime`.
- [ ] Run NPC EditMode tests and confirm compilation reaches the client tests.

### Task 2: Client Queue Capacity And Spawn

**Files:**
- Create: `Assets/NPC/Runtime/Clients/ClientQueueController.cs`
- Create: `Assets/NPC/Runtime/Clients/ClientQueueEntry.cs`
- Create: `Assets/NPC/Runtime/Clients/ClientNpc.cs`
- Create: `Assets/NPC/Tests/EditMode/ClientQueueControllerTests.cs`

- [ ] Write failing tests for four-slot capacity, no fifth spawn, and rented NPC registration.
- [ ] Run `Otval.NPC.Tests` and confirm those tests fail because the client queue types do not exist.
- [ ] Implement minimal queue spawn logic using `NpcPool.RentRandom`, queue slots, order definitions, and `ClientNpc.Initialize`.
- [ ] Run `Otval.NPC.Tests` and confirm the capacity tests pass.

### Task 3: Client Interaction And Item Delivery

**Files:**
- Modify: `Assets/NPC/Runtime/Clients/ClientNpc.cs`
- Test: `Assets/NPC/Tests/EditMode/ClientNpcInteractionTests.cs`

- [ ] Write failing tests for first interaction revealing the request, wrong `ItemId` rejection, matching `ItemId` acceptance, and player hand clearing.
- [ ] Run `Otval.NPC.Tests` and confirm the interaction tests fail for missing behavior.
- [ ] Implement `IInteractionTarget` on `ClientNpc`, bubble visibility, `ItemId` comparison through `HeldItemController`, and accepted item socket placement.
- [ ] Run `Otval.NPC.Tests` and confirm interaction tests pass.

### Task 4: State Machine Movement And Exit

**Files:**
- Create: `Assets/NPC/Runtime/Clients/States/ClientBaseState.cs`
- Create: `Assets/NPC/Runtime/Clients/States/ClientEnterState.cs`
- Create: `Assets/NPC/Runtime/Clients/States/ClientWaitState.cs`
- Create: `Assets/NPC/Runtime/Clients/States/ClientExitState.cs`
- Modify: `Assets/NPC/Runtime/Clients/ClientNpc.cs`
- Modify: `Assets/NPC/Runtime/Clients/ClientQueueController.cs`
- Test: `Assets/NPC/Tests/EditMode/ClientNpcStateTests.cs`

- [ ] Write failing tests for movement to assigned slot, queue compaction after acceptance, and pool return after exit.
- [ ] Run `Otval.NPC.Tests` and confirm movement/exit tests fail for missing states.
- [ ] Implement state classes and wire them through the local `StateMachine`.
- [ ] Run `Otval.NPC.Tests` and confirm movement/exit tests pass.

### Task 5: Unity Verification

**Files:**
- Validate: `Assets/StateMachine/*.cs`
- Validate: `Assets/NPC/Runtime/Clients/**/*.cs`

- [ ] Run script validation or Unity EditMode tests for `Otval.NPC.Tests`.
- [ ] Read Unity console errors after compilation.
- [ ] Fix any compile or test failures without touching unrelated dirty files.
