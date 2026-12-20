# SpriteMotion export contract — metadata v1

Status: proposed contract for export implementations and independent validators.

## Goals

Describe the exact source, frame sequence and playback semantics of an export so PNG sequences, sprite sheets and GIFs can be reproduced and checked. Metadata is a sidecar; it must never be used to rewrite the source asset.

## Preservation requirements

- Include the SHA-256 of the original imported file and its pixel dimensions.
- Strict Preservation exports must be composed only from source pixels using the approved rigid-part transforms and transparent cut-outs.
- No AI-generated, inpainted, recoloured or inferred pixels are permitted in Strict Preservation.
- Reconstruction exports must be explicitly labelled and record which content was inferred/generated and which model or manual edit produced it.
- Preserve alpha. Do not flatten onto an opaque background unless the user explicitly selects one.
- Record the resampling policy. Pixel-art default: nearest-neighbour.
- The exporter must not overwrite the original source file.

## Metadata JSON shape

The following is an illustrative v1 shape; implementations must validate types, required fields and supported enum values before writing.

```json
{
  "schema": "spritemotion.export",
  "schema_version": "1.0.0",
  "export_id": "stable-export-id",
  "created_utc": "2026-12-20T00:00:00Z",
  "mode": "strict_preservation",
  "source": {
    "sha256": "64 lowercase hexadecimal characters",
    "file_name": "source.png",
    "mime_type": "image/png",
    "width": 256,
    "height": 256,
    "color_space": "sRGB",
    "has_alpha": true
  },
  "animation": {
    "name": "walk",
    "fps": 8,
    "frame_count": 8,
    "loop": true,
    "loop_count": 0,
    "frame_order": "left_to_right",
    "frame_duration_ms": [125, 125, 125, 125, 125, 125, 125, 125]
  },
  "frames": {
    "width": 256,
    "height": 256,
    "origin": "top_left",
    "pivot": {"x": 128, "y": 224},
    "coordinate_units": "source_pixels"
  },
  "sprite_sheet": {
    "layout": "horizontal",
    "columns": 8,
    "rows": 1,
    "gutter": 0,
    "extrusion": 0
  },
  "render": {
    "resampling": "nearest",
    "alpha": "straight",
    "background": "transparent",
    "generated_pixels": false
  },
  "provenance": {
    "app_version": "unknown",
    "rig_schema_version": "unknown",
    "model": null,
    "model_version": null,
    "inference_notes": []
  }
}
```

## Field rules

- `schema` is exactly `spritemotion.export`; `schema_version` is semantic version text.
- `mode` is `strict_preservation` or `reconstruction`.
- `source.sha256` is required and must match the imported source at export time.
- Width, height, FPS and frame count are positive integers.
- `frame_duration_ms` has exactly one positive integer per frame. If present, its length equals `frame_count`.
- `loop` is boolean. `loop_count=0` means infinite looping; positive values mean that many repeats after the initial play. The GIF writer must map this to its format's loop convention and document any unavoidable difference.
- Pivot coordinates are in source-pixel coordinates, with origin at the top-left. Fractional values are allowed only if the renderer explicitly supports them; Strict Preservation should prefer integer pivots.
- Sprite-sheet dimensions must equal columns/rows multiplied by frame dimensions plus gutters/extrusion.
- Alpha mode must be declared; do not silently premultiply or discard alpha.
- Unknown required enum values cause validation failure, not a guessed fallback.
- Reconstruction mode must set `generated_pixels=true` when generated pixels are present and include provenance notes.

## Export outputs

### PNG sequence
- One transparent PNG per frame, stable zero-padded ordering.
- Sidecar metadata JSON.
- All frames have identical dimensions unless the format explicitly supports variable frame bounds (v1 does not).

### Sprite sheet
- Horizontal or vertical layout, fixed frame cell dimensions.
- Transparent gutters by default; no extrusion unless explicitly requested.
- Sidecar metadata describes layout, cell size, pivot and frame order.

### GIF
- Preserve per-frame timing from `frame_duration_ms` within GIF format limitations.
- Validate actual encoded delays by decoding the resulting GIF; do not trust only the requested FPS.
- Preserve loop intent and transparency where supported; report format limitations rather than silently flattening.
- GIF is palette-based. Quantization may alter colours; Strict Preservation must expose this limitation and offer PNG sequence/sprite sheet as the lossless alternative.

## Validation matrix

| Area | Required check |
|---|---|
| Source integrity | Recompute SHA-256; compare with imported hash |
| Frame count/order | Decode outputs and verify count and deterministic order |
| Dimensions | Verify every frame and sheet cell dimensions |
| Alpha | Verify transparent pixels remain transparent |
| Timing | Decode GIF and compare delays with requested values within format granularity |
| Loop | Inspect encoded loop extension and compare intent |
| Pivot | Verify pivot is within frame bounds and identical across metadata/preview |
| Sheet layout | Recompute total dimensions from cells, rows, columns and gutters |
| Memory | Reject or stream exports above configured pixel/byte budget; never crash silently |
| Round trip | Re-import sheet/metadata and reconstruct the same frame order and timing |

## Error handling

Return structured errors with a stable code, field/path and human-readable explanation. Never silently coerce invalid timing, missing frames, mismatched dimensions or source-hash mismatches. Export should be atomic: write to a temporary destination, validate by decoding, then rename into the final destination.

## Open questions before implementation

- Confirm the current Unity exporter’s timing and pivot conventions and map them explicitly.
- Confirm GIF library delay granularity and loop-count semantics with decode-based tests.
- Set a configurable memory budget based on Android device testing.
- Decide whether the sidecar is named `<export-base>.spritemotion.json` or `metadata.json` within an export folder.
