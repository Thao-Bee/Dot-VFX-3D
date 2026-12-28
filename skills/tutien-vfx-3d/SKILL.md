---
name: tutien-vfx-3d
description: Author and review original stylized 3D combat effects and motion for the TuTien Unity project. Use for martial arts, elemental techniques, combos, impact, ground response, effect prefabs, and matched concept-to-motion review. Not for unrelated engine installation or copied game assets.
---

# TuTien VFX 3D

Deliver effects that can live in a Unity game, not just persuasive stills. The canonical training project is `TuTien-VFX-3D/` in the Dot-VFX-3D repository. Use the owner's current brief, repo and authorized assets. Load the Unity skill and relevant versioned API docs for Unity work. Work cloud-only when directed. Never assume approval to install an engine/skill, sign in, publish, overwrite source, move a branch by force, or use third-party assets.

## Choose the study
1. Parse combat law: root, realm, technique, mastery, resource, source bone, aim, reach, contact tick(s), recovery/cancel, counterplay. If lore is unstated use [combat contract](../../docs/01-combat-contract.md) as provisional project convention. For phàm nhân use [unarmed motion and force](references/unarmed.md): hands/feet and body inertia, no weapons or magical elemental effects unless changed by owner. An actual hit is separate from VFX.
2. Author a reference brief with three beats: preparation, force in motion, contact/release. Use approved concept files or original low-cost sketches. No visual prompt alone is proof. Read [style and layers](references/style-and-layers.md) for the shot, scale cue and shape rules.
3. In the canonical arena, isolate and inspect a clean body motion first, then core shape, edge/pigment, impact, secondary, world-contact and release. Model the actual 3D path, not a camera-facing drawing alone. At minimum check side, rear/over-shoulder, and elevated viewpoints. Keep fixed seed, cast coordinates, tick rate, camera and previous take. Mark attachment/release events.
4. Make animation/FX deterministic at arbitrary time; loop only where the action persists. Choose mesh ribbons, hard masks/flipbooks, billboard fragments, Particle System or VFX Graph according to shape, depth and budget. No compulsory glow/rings/sparks. Distinct layers end at distinct times; spend the budget on the contact players must see. Lower decorative count/complexity without removing warning, hit timing or readability.
5. Capture the native Unity take with camera locked, then a second view. Use [review rubric](references/review.md) and the local viewer `scripts/review.html` for matched art vs the actual footage/frames. Fix one observable mismatch, preserve the prior version, re-record at the same lens, time and anchors; review full speed, slow, frame by frame and tail. Static concept is not the in-engine asset. No fabricated render, score or FPS.
6. Deliver the source/reusable asset, version and dependencies, capture/registration metadata, frame range and one correction with evidence. If Editor/GPU/authorized reference is absent, distinguish source/data tests from compile, real rendered frames, build and profiler. Keep source, design, captured take and edited preview separate. Do not expose private/copyrighted material or copy a proprietary style asset.

## Tools
- `scripts/review.html`: locally select concept image and a numbered PNG/JPEG frame folder; choose anchors on art/film via coordinates or clicks, uniform scale, compare side-by-side/blend/wipe/motion, scrub, step, play.
- `scripts/check_capture.py`: optional frame metadata verifier; compares size, exact duplicates and per-pair pixel changes, not visual quality. See review guide for invocation.
- Canonical project contains a seed/tick based playback inspector and unarmed test catalog, initially source-only. Extend it with new sequences rather than replacing previous effect libraries. Use profiler on intended hardware before production performance claims.
