# Physiological Health System

## Status

This document describes the implementation boundary for the first development stage. It is intentionally additive: existing SS14 body, damage, bloodstream, surgery, and health-analyzer behavior remains authoritative until a replacement is implemented and tested.

## Verified engine integration points

- `BodySystem` owns organ containers, insertion/removal events, and relaying. Its source explicitly excludes player-facing physiology such as blood and breathing.
- `InitialBodySystem` spawns the organ entities declared by `InitialBodyComponent` and restores configured parent/child relations.
- `DetachableOrganSystem.Detach` creates a detached body, moves the selected organ and all descendants, and preserves the organ entities themselves. Existing visual-organ and marking components therefore remain attached to the same entities during detachment.
- `DamageableSystem.ChangeDamage` raises `BeforeDamageChangedEvent`, applies resistance/global modifiers, then raises `DamageDealtEvent`. The current `InjurableComponent` path stores damage on the entity receiving that event.
- Base anatomy prototypes define external parts and internal organs as organ entities, but do not generally give those organ entities their own damage containers. Ordinary mob damage is therefore not yet anatomically localized.
- `BloodstreamSystem` already owns the authoritative blood solution, bleed accumulation, blood loss, puddle creation, and systemic blood-loss damage. New local bleeding must feed this system rather than create a second blood reservoir.
- `HealthAnalyzerUiState` is shared by the health analyzer and cryo pod. Extending it requires preserving compatibility with both clients.

## Design invariants

1. A character has one authoritative systemic bloodstream. Local wounds are sources of blood loss, not independent blood pools.
2. Anatomical state belongs to organ entities, so detachment, transplantation, and appearance/marking preservation operate on the same persistent entity.
3. Structural damage, perfusion, nerve function, pain perception, and consciousness are distinct variables. Numbness or analgesia must never erase structural injury or systemic consequences.
4. Organ physiology is layered over `BodySystem`; `BodySystem` itself is not expanded into a monolithic physiology manager.
5. Existing damage APIs and non-organ entities must retain their current behavior unless an explicit anatomical routing path applies.
6. Every new networked field must have a defined server authority, replication behavior, and a test covering state changes.
7. Medical UI reports authoritative server state and must remain usable from the cryo pod.

## First vertical slice

The first playable slice should be deliberately narrow:

- Add per-organ anatomical state for structural integrity, vascular integrity, nerve integrity, and active local bleeding.
- Add a server/shared system that validates organ-to-body ownership and computes local consequences from explicit wound input.
- Route local bleeding into the existing bloodstream bleed mechanism exactly once; do not directly subtract blood in a second system.
- Make the first damage source explicit and testable (a targeted wound operation), rather than silently guessing hit locations from the current aggregate mob damage API.
- Extend the health analyzer with an anatomical report only after the state model and replication contract are stable.
- Add integration tests for organ state initialization, damage changes, detachment persistence, and one-time systemic bleed contribution.

## Damage localization decision

The current damage model applies damage to the entity that receives `DamageDealtEvent`. Standard humanoid organ prototypes are contained entities and are not generally the recipient of melee/projectile damage. Treating aggregate mob damage as if it identified a specific limb would invent information that the current event does not carry.

Accordingly, anatomical localization must be introduced at a point where an actual target region is known (for example, a hit-location result produced by combat), or through an explicit targeted wound API. It must not be inferred from damage type alone. This avoids arbitrary limb selection and keeps damage totals from being counted twice.

## Planned stages

1. Anatomical state and targeted wound API, with integration tests.
2. Local vascular damage and systemic bleeding integration.
3. Nerve function, motor impairment, and separated pain signaling.
4. Organ-specific function and systemic perfusion/shock.
5. Surgical repair, amputation edge cases, and functional prostheses.
6. Anatomical health-analyzer presentation.
7. Balance, performance, regression, and multiplayer replication testing.

## Current limitations

This stage does not yet change gameplay. It records the verified integration boundaries and prevents the first implementation from conflating aggregate damage with anatomical injury. No build or test result is claimed by this document.
