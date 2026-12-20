# Optional Bitmapflow post-process (manual, non-authoritative)

## Why this is external

The user's Bitmapflow fork is a standalone Godot application. Its README documents Windows/Linux executables and source compilation with Godot 3.2.3+, Rust nightly and OpenCV 4.x. It is not a documented CLI, Unity package, Android library or hosted worker. The integration therefore remains manual and optional.

Bitmapflow estimates optical flow between existing frames and blends pixels. Its README explicitly says results are imperfect and often need hand editing. It works best with planar 2D motion, unchanged pixel brightness and native-resolution pixel art. It is a poor fit for view changes, blinking lights, explosions and other changing brightness.

## Safe workflow

1. In Unity, finish and approve the key poses first.
2. Use the existing **Build Animation** path to render the original-pixel keyframes.
3. Keep a copy of the unmodified PNG keyframes and the original sprite. Never overwrite either.
4. On a supported Windows/Linux machine, open the rendered PNG frames or spritesheet in Bitmapflow.
5. Start with one in-between per pair and a motion multiplier of 1.0. Use seamless looping only for cyclic animations.
6. Export to a new folder. Do not overwrite the Unity-rendered source frames.
7. Compare the candidate against the keyframes at native pixel scale. Reject frames with ghosting, doubled outlines, palette drift, transparent halos, silhouette breaks, foot sliding or unexpected detail changes.
8. Keep the original keyframes as the authoritative animation. Treat the Bitmapflow sequence as a presentation variant until a future importer performs palette/alpha/silhouette QA.

## Preservation rules

- Bitmapflow is never part of **Strict Preservation** by default. Optical-flow blending can create new colours and intermediate alpha values.
- Do not use it to invent a new action from one still; it only interpolates between existing frames.
- Do not use it to infer front/back/three-quarter views.
- Do not use it for critical gameplay collision silhouettes without separate frame-by-frame review.
- For pixel art, use the sprite's native resolution; avoid upscaling before optical flow.
- If output must be pixel-art consistent, a future QA/import stage must snap colours to the approved source palette and verify alpha and silhouette. Palette snapping alone does not repair geometric ghosting.

## Android

The README's prebuilt releases target Windows and Linux. Do not expect Bitmapflow itself to run on the user's Android phone. A later hosted worker would need a separately implemented, licensed optical-flow backend; this fork's GUI application should not be treated as an API.
