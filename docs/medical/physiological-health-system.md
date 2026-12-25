# Physiological Health System

## Implemented in this branch

- Every entity inheriting from `OrganBase` now receives a networked `AnatomicalPartComponent` with independent soft-tissue, bone, vascular, and nerve injury values.
- `AnatomicalPartSystem.ApplyTrauma` and `TreatTrauma` provide the authoritative API for adding and repairing injuries. Values are clamped to 0-100. Ranged projectile and hitscan damage now also route to the selected anatomical zone (Ctrl+R cycles zones) and derive tissue injury from the damage types actually dealt.
- Vascular injury creates a local wound bleed rate. `BloodstreamSystem.TickBleed` now raises `BleedModifierEvent` even when the aggregate bleed counter is zero, allowing local wounds to contribute to the existing bloodstream tick. The anatomical system adds each wound once and reduces its rate using the body's existing clotting/reduction value.
- Local vascular injury reduces perfusion at the injured part; systemic blood loss then reduces perfusion throughout the body. Functional capacity now feeds walk/sprint speed modifiers for legged species; legless species retain their normal baseline, and baseline leg-presence flags survive amputation so double amputees do not regain normal speed. The system also exposes a nociceptive signal. Nerve injury and poor perfusion reduce the signal without removing structural damage.
- Organ injury is stored on the organ entity itself. Existing detachment moves that same entity, so injury state and existing visual/marking data remain with the detached part.
- Health analyzer and cryo pod share an extended networked UI state. The client now displays affected organs with tissue, bone, vascular, nerve, wound bleeding, perfusion, functional capacity, and nociceptive-signal values.
- Integration tests cover injury accumulation, wound-rate reduction after treatment, pain/function calculations, leg-trauma movement penalties, and the inclusion of a local wound in the containing body's bloodstream bleed tick.

## Architecture decisions

- `BodySystem` remains responsible for body containers, insertion/removal events, and organ relationships. It is not turned into a monolithic physiology manager.
- `BloodstreamSystem` remains the single authority for the blood solution, blood loss, puddles, and systemic blood-loss damage. Anatomical wounds feed its existing bleed tick; there is no second blood reservoir.
- Structural injury, perfusion, nerve function, functional capacity, and nociceptive signaling remain separate. A lack of pain signaling does not cancel injury or systemic blood loss.
- The medical analyzer is a reporting surface, not the authority for physiological state.

## Important limitations — not yet implemented

This is a real code foundation, not the complete physiology overhaul.

1. Ranged projectiles and hitscan now carry the shooter's selected body zone and apply localized injury. The default `Random` zone retains legacy aggregate damage. Melee, explosions, environmental damage, and other non-ranged hit sources still do not identify a struck organ and are not yet anatomically localized.
2. Leg injury affects overall walk/sprint speed, but gait, falling, jumping, individual limb control, grip strength, and arm/hand action restrictions are not yet implemented. Nociceptive signal is calculated and reported but is not yet connected to conscious pain perception.
3. Analgesics and the existing pain-numbness trait are not yet wired into the new nociceptive signal.
4. Organ-specific heart, lung, liver, and kidney failure; oxygen delivery; systemic shock; and recovery are not yet simulated.
5. The repository has surgical tools but no general surgical replacement workflow in the inspected code. Surgical repair, amputation procedures, compatible prosthetic parts, power/battery behavior, and prosthesis control are not yet implemented.
6. The test added here covers the local anatomical calculations. Full integration tests for bloodstream loss, detachment, replication, analyzer rendering, surgery, and prostheses are still required.

## Next implementation stages

1. Extend explicit hit-location routing to melee, explosions, and other relevant damage sources without double-counting legacy mob damage.
2. Connect limb function to movement, hand/grip actions, and consciousness/pain perception.
3. Add organ-specific physiology and systemic shock/perfusion feedback.
4. Add surgical treatment, amputation, transplantation, and functional prostheses.
5. Expand integration tests and balance/performance testing.

No successful build or test run is claimed until the repository's CI or a local .NET 10 build completes.
