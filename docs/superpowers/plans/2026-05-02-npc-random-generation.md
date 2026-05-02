# NPC Random Generation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a runtime NPC variant catalog and pooled NPC spawning service that combines heads and bodies of the same sex.

**Architecture:** Add a focused `Assets/NPC` module with runtime data types, a ScriptableObject part catalog, a variant builder, a pooled NPC instance component, and a scene service. Tests drive the public behavior before runtime code is added.

**Tech Stack:** Unity 6000.4, C#, NUnit EditMode tests, UnityEngine prefab instantiation.

---

### Task 1: Runtime Assemblies and Variant Catalog

**Files:**
- Create: `Assets/NPC/Runtime/NPC.Runtime.asmdef`
- Create: `Assets/NPC/Tests/EditMode/NPC.Tests.asmdef`
- Create: `Assets/NPC/Runtime/NpcSex.cs`
- Create: `Assets/NPC/Runtime/NpcVariantDefinition.cs`
- Create: `Assets/NPC/Runtime/NpcPartCatalog.cs`
- Create: `Assets/NPC/Runtime/NpcVariantCatalogBuilder.cs`
- Test: `Assets/NPC/Tests/EditMode/NpcVariantCatalogBuilderTests.cs`

- [ ] **Step 1: Write failing variant builder tests**

Create tests proving same-sex body/head combinations, `Any` filtering, and empty catalog skipping.

- [ ] **Step 2: Run EditMode tests to verify they fail**

Run: Unity EditMode tests for `Otval.NPC.Tests`.
Expected: compile/test failure because NPC runtime types do not exist.

- [ ] **Step 3: Implement minimal catalog types**

Create the runtime asmdef, enum, ScriptableObject catalog, immutable variant definition, and builder.

- [ ] **Step 4: Run tests to verify they pass**

Run: Unity EditMode tests for `Otval.NPC.Tests`.
Expected: all NPC variant builder tests pass.

### Task 2: NPC Instance Application

**Files:**
- Create: `Assets/NPC/Runtime/NpcInstance.cs`
- Test: `Assets/NPC/Tests/EditMode/NpcInstanceTests.cs`

- [ ] **Step 1: Write failing instance tests**

Create tests proving an instance applies a variant by instantiating body and head under separate containers, tracks the current variant, and clears old visual children when reapplied.

- [ ] **Step 2: Run EditMode tests to verify they fail**

Run: Unity EditMode tests for `Otval.NPC.Tests`.
Expected: compile/test failure because `NpcInstance` does not exist.

- [ ] **Step 3: Implement minimal instance behavior**

Create `NpcInstance` with `ApplyVariant`, `ClearVisuals`, `MarkRented`, and `MarkReturned`.

- [ ] **Step 4: Run tests to verify they pass**

Run: Unity EditMode tests for `Otval.NPC.Tests`.
Expected: instance tests pass with existing catalog tests.

### Task 3: Runtime NPC Pool

**Files:**
- Create: `Assets/NPC/Runtime/NpcPrewarmMode.cs`
- Create: `Assets/NPC/Runtime/NpcPool.cs`
- Test: `Assets/NPC/Tests/EditMode/NpcPoolTests.cs`

- [ ] **Step 1: Write failing pool tests**

Create tests proving `PoolOnly` prewarms a fixed number, `AllVariants` prewarms one per variant, `RentRandom` activates and positions NPCs, `Return` disables them, and growth can be disabled.

- [ ] **Step 2: Run EditMode tests to verify they fail**

Run: Unity EditMode tests for `Otval.NPC.Tests`.
Expected: compile/test failure because `NpcPool` does not exist.

- [ ] **Step 3: Implement minimal pool behavior**

Create `NpcPool` with catalog initialization, hidden pool root creation, prewarm modes, random variant selection, rent, return, and optional growth.

- [ ] **Step 4: Run tests to verify they pass**

Run: Unity EditMode tests for `Otval.NPC.Tests`.
Expected: all NPC tests pass.

### Task 4: Unity Import and Verification

**Files:**
- Modify as needed: `Assets/NPC/**`

- [ ] **Step 1: Validate scripts and wait for Unity compilation**

Use Unity MCP script validation and editor state checks.

- [ ] **Step 2: Run NPC EditMode tests**

Run: Unity EditMode tests for `Otval.NPC.Tests`.
Expected: all NPC tests pass.

- [ ] **Step 3: Check console**

Read Unity console errors.
Expected: no compilation errors from the NPC module.
