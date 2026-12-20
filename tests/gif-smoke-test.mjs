import { encodeGif } from '../web-companion/gif-encoder.mjs';

function countGifFrames(bytes) {
  if (String.fromCharCode(...bytes.subarray(0, 6)) !== 'GIF89a') {
    throw new Error('Output does not start with GIF89a');
  }
  if (bytes[bytes.length - 1] !== 0x3b) throw new Error('GIF trailer is missing');
  let offset = 6;
  const logicalScreenPacked = bytes[offset + 4];
  offset += 7;
  if (logicalScreenPacked & 0x80) offset += 3 * (1 << ((logicalScreenPacked & 7) + 1));
  let frames = 0;
  while (offset < bytes.length) {
    const marker = bytes[offset++];
    if (marker === 0x3b) break;
    if (marker === 0x21) {
      offset++; // extension label
      while (true) {
        const size = bytes[offset++];
        if (size === 0) break;
        offset += size;
      }
    } else if (marker === 0x2c) {
      offset += 8;
      const packed = bytes[offset++];
      if (packed & 0x80) offset += 3 * (1 << ((packed & 7) + 1));
      offset++; // LZW minimum code size
      while (true) {
        const size = bytes[offset++];
        if (size === 0) break;
        offset += size;
      }
      frames++;
    } else {
      throw new Error('Unexpected GIF block marker 0x' + marker.toString(16));
    }
    if (offset > bytes.length) throw new Error('GIF block exceeds output bounds');
  }
  return frames;
}

const pixels = new Uint8ClampedArray([
  255, 0, 0, 255, 0, 0, 0, 0,
  0, 0, 0, 0, 255, 0, 0, 255,
  0, 0, 255, 255, 0, 0, 0, 0,
  0, 0, 0, 0, 0, 255, 0, 255,
]);
const output = encodeGif(pixels, 2, 2, { delay: 125, loop: true });
const frames = countGifFrames(output);
if (frames !== 2) throw new Error('Expected 2 GIF frames, got ' + frames);
console.log('PASS: GIF encoder writes a valid two-frame transparent GIF');
