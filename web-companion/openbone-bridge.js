import { registerPlugin } from '@capacitor/core';

// Native implementation is registered by MainActivity. The web fallback remains
// intentionally empty: the articulated preview is available only in the Android app.
export const OpenBone = registerPlugin('OpenBone');

import { GIFEncoder, quantize, applyPalette } from 'gifenc';

export function encodeGif(rgbaFrames, width, height, options = {}) {
  const frameBytes = width * height * 4;
  if (!(rgbaFrames instanceof Uint8Array || rgbaFrames instanceof Uint8ClampedArray) ||
      !Number.isInteger(width) || !Number.isInteger(height) ||
      width < 1 || height < 1 || rgbaFrames.length === 0 ||
      rgbaFrames.length % frameBytes !== 0) {
    throw new Error('Invalid RGBA frame buffer or dimensions');
  }
  const frameCount = rgbaFrames.length / frameBytes;
  const totalPixels = width * height * frameCount;
  if (totalPixels > 16000000 || width > 65535 || height > 65535) {
    throw new Error('GIF exceeds the 16-megapixel animation safety limit');
  }
  let opaqueCount = 0;
  for (let i = 3; i < rgbaFrames.length; i += 4) {
    if (rgbaFrames[i] >= 128) opaqueCount++;
  }
  const opaque = new Uint8Array(Math.max(4, opaqueCount * 4));
  let cursor = 0;
  for (let i = 0; i < rgbaFrames.length; i += 4) {
    if (rgbaFrames[i + 3] >= 128) {
      opaque[cursor++] = rgbaFrames[i];
      opaque[cursor++] = rgbaFrames[i + 1];
      opaque[cursor++] = rgbaFrames[i + 2];
      opaque[cursor++] = 255;
    }
  }
  const opaquePalette = opaqueCount ? quantize(opaque.subarray(0, cursor), 255, { format: 'rgb565' }) : [[0, 0, 0]];
  const palette = [[0, 0, 0], ...opaquePalette];
  const delay = Math.max(20, Math.round(options.delay || 100));
  const loop = options.loop !== false;
  const gif = GIFEncoder({ initialCapacity: Math.max(4096, Math.min(rgbaFrames.length, 1 << 20)) });
  for (let frame = 0; frame < frameCount; frame++) {
    const rgba = rgbaFrames.subarray(frame * frameBytes, (frame + 1) * frameBytes);
    const indexed = applyPalette(rgba, opaquePalette, 'rgb565');
    for (let pixel = 0; pixel < indexed.length; pixel++) {
      const alpha = rgba[pixel * 4 + 3];
      indexed[pixel] = alpha < 128 ? 0 : indexed[pixel] + 1;
    }
    const frameOptions = { delay, dispose: 2, transparent: true, transparentIndex: 0 };
    if (frame === 0) {
      frameOptions.palette = palette;
      if (loop) frameOptions.repeat = 0;
    }
    gif.writeFrame(indexed, width, height, frameOptions);
  }
  gif.finish();
  return gif.bytes();
}
