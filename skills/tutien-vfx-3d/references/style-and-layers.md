# From motion brief to a real-time effect

## The stage of the idea
Record who/what/where and 3 separate moments: before commit, body of action, contact/release. Lock scale in metres, frame, focal length, origin axis, target point and ground clearance. Use actual reference style, not named commercial skills. Sketch how broad the shape is relative to the character and draw the important holes where the actor/target remains readable.

## Construction
| Layer | Shape | Motion job | Material |
|---|---|---|---|
| Motion core | tapered arc, mesh volume/ridge, segmented limb trail, rotating/transformed geometry | lead the eye along actual attack | opaque or cutout pigment; sharper edge |
| Edge/secondary core | broken offset shapes with their own thickness, no continuous outline by default | reveal acceleration/path and negative space | flat value groups, limited local emission |
| Contact flash | mark real contact point/normal/time | one crisp peak, decays quickly | small light/ink change; no mandatory whole-screen flash |
| Air response | sparse dragged streak/fragment | direction, then drag and breakup | alpha/short hard accents |
| Ground response | near-foot/wall contact, dust lobes and debris | pressure outward, dissipates later | opaque/alpha surface-relative shapes |
| Tail/release | detached islands and shrinking holes, no false hit | lost energy/different velocities, ends clean | independent clock |

Build the 3D carrier volume first. Evaluate at edge-on, caster-side and elevated views. Use separate materials and primitive counts only where needed. Keep the dark/pigment mass visible even at peak intensity. Direction is told by alignment and differential velocities, not by adding many lines. If a mask reveals a shape, its red/alpha or other channel convention, linear/sRGB, padding, dimensions, orientation and frame clock are declared. Vary irregular islands and reveal/cut boundaries; animating only offsets inside an unchanged outline is usually too uniform. A flipbook loops only inside its active period, release has a last zero-coverage frame or explicit gate. Never sample whole atlas as a frame.

## Declared metrics
For each study choose visual read distance, max effect count, CPU/GPU frame deltas and particle/vertex budgets. Run worst simultaneous casts and low/normal/high if hardware is available. Keep no per-event GameObject/Material allocations after pool warm-up; bound transparent overdraw and giant full-screen quads. Sample at simulation tick, not at capture frame index. A viewer/compressed preview cannot establish performance; a still cannot establish timing. Keep actual assets and deps available, disclose blockers.

## Palette for the mortal track
Stone training hall: slate #263840, floor #425355, boundary #617474, warm wood #92694A, rối #C5D1C7, opposing dummy #8B5445, accent #E8CB85. Dust #AE9573; ink edge #34302B; brief contact highlight #FFF2D8. Grounded pressure, clean anime graphic cuts with warmer soft dust, no fire/sparks shaped as elemental lightning. Later roots need new palettes/shapes, not recoloring the mortal layer.
