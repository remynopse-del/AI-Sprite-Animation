# Touch Rig Editor — vertical-slice design

Status: proposal for implementation; not a claim that the editor exists.

## Goal

Deliver the smallest phone-usable manual rigging slice without changing the current pose/project schema or altering the source image. The first slice is a single imported sprite, one canvas, manually authored rigid-part masks, and pivot/joint markers.

## Non-negotiable preservation contract

1. Keep the imported source bytes immutable. Record SHA-256 at import and verify it before export.
2. Treat masks, pivots, joints and transforms as editable metadata layered over the source. Never paint into the source image.
3. Strict Preservation is the default: transform rigid cut-out parts only. No mesh warping, generated pixels, recolouring, inpainting or resampling that changes source artwork.
4. Use nearest-neighbour sampling for pixel art and integer-scale preview where possible.
5. If a mask overlaps or leaves a gap, show it for manual correction. Do not silently synthesize missing pixels.
6. AI mask/pose suggestions, if later added, are proposals with confidence and provenance; user acceptance is required. Rejection/undo must restore the prior state.
7. Keep Reconstruction outputs in a separate layer/document branch from Strict Preservation.

## First vertical slice

### Canvas and navigation
- Fit-to-screen initial view; pinch zoom and two-finger pan.
- One-finger drag selects/moves a selected handle or paints only while a mask tool is active.
- Provide explicit tool modes: Select, Brush, Eraser, Polygon, Pivot, Joint.
- Show a pixel grid only at high zoom; never bake it into exports.
- Include reset-view and undo/redo.

### Masks
- Begin with manually authored polygon masks; add brush/eraser refinement.
- Each mask has a stable ID, label, z-order, visibility, and editable polygon/bitmap representation.
- Mask geometry references source-image coordinates, not screen coordinates.
- Use an explicit feather value defaulting to zero. Strict Preservation should not soften or invent edge pixels.
- Support hide/show and lock to avoid accidental edits.

### Pivots and joints
- A pivot is a point in source-image coordinates attached to a part.
- A joint connects two part IDs and stores its parent/child relationship and allowed rotation range.
- Show handles at a touch-friendly screen size independent of zoom.
- Validate missing parent IDs, cycles, duplicate IDs and out-of-bounds pivots.

### Save/reopen
- Save project metadata separately from source bytes.
- Persist source SHA-256, source dimensions, coordinate-space version, masks, pivots, joints, tool settings and schema version.
- Reopening must verify the source hash. If the source is missing or changed, open read-only and request relinking; never silently substitute another image.

## Suggested interaction sequence

1. Import a PNG/WebP/JPEG and compute source SHA-256.
2. Create a project with the source locked.
3. Add a torso polygon, then limb masks; refine with brush/eraser.
4. Place pivots at joints and connect parent/child parts.
5. Preview a simple rotation using rigid attachments only.
6. Undo/redo mask and pivot edits.
7. Save, close, reopen and verify identical source hash and metadata.
8. Export a still-frame comparison and confirm every output pixel is sourced from the original image (apart from transparent cut-out composition).

## Acceptance tests

- Source file SHA-256 before and after editing is identical.
- Project save/reopen preserves source hash, dimensions, masks, pivots and joints.
- Pan/zoom does not alter stored source coordinates.
- Undo/redo restores exact prior metadata.
- Invalid cycles, missing part references and out-of-range pivots are rejected with actionable errors.
- Strict Preservation export contains no generated or interpolated artwork.
- Alpha edges and cut-outs are visually inspectable at 1x nearest-neighbour scale.
- Touch targets remain usable on a narrow Android screen.
- A project with no masks can still be opened and previewed as a whole-image asset.

## Explicitly deferred

- Automatic person segmentation and pose estimation.
- Multi-angle reconstruction or hidden-side generation.
- Mesh deformation, physics and cloth simulation.
- Multi-character scenes and collaborative editing.
- A new competing rig schema.

## Implementation boundary

Before implementation, inspect and reuse the existing Unity/Pose Agent data contract. Add adapters only where necessary; do not introduce a parallel schema. Keep this design document in `docs/rig-editor/` and implementation code in the already-approved editor/runtime ownership areas.
