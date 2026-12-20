import { registerPlugin } from '@capacitor/core';

// Native implementation is registered by MainActivity. The web fallback remains
// intentionally empty: the articulated preview is available only in the Android app.
export const OpenBone = registerPlugin('OpenBone');

export { encodeGif } from './gif-encoder.mjs';
