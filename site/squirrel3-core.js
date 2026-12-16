// Browser-side parity probe for Physics.Numerics.Squirrel3.
// Keep arithmetic explicitly modulo 2^32; this mirrors the C# unchecked uint contract.
const UINT32_SCALE = 1 / 4294967296;
const ENTITY_DOMAIN = 0xA511E9B3;
const TICK_DOMAIN = 0x63D83595;
const PURPOSE_DOMAIN = 0xB8D5A4F1;

export function squirrel3Hash(position, seed) {
  let value = position >>> 0;
  value = Math.imul(value, 0xB5297A4D) >>> 0;
  value = (value + (seed >>> 0)) >>> 0;
  value = (value ^ (value >>> 8)) >>> 0;
  value = (value + 0x68E31DA4) >>> 0;
  value = (value ^ (value << 8)) >>> 0;
  value = Math.imul(value, 0x1B56C4E9) >>> 0;
  value = (value ^ (value >>> 8)) >>> 0;
  return value >>> 0;
}

export function squirrel3Unit(position, seed) {
  return squirrel3Hash(position, seed) * UINT32_SCALE;
}

// SquirrelNoise5 1D browser parity probe; signed position bits match the C# contract.
export function squirrelNoise5Hash(position, seed) {
  let value = position | 0;
  value = Math.imul(value, 0xD2A80A3F) >>> 0;
  value = (value + (seed >>> 0)) >>> 0;
  value = (value ^ (value >>> 9)) >>> 0;
  value = (value + 0xA884F197) >>> 0;
  value = (value ^ (value >>> 11)) >>> 0;
  value = Math.imul(value, 0x6C736F4B) >>> 0;
  value = (value ^ (value >>> 13)) >>> 0;
  value = (value + 0xB79F3ABB) >>> 0;
  value = (value ^ (value >>> 15)) >>> 0;
  value = Math.imul(value, 0x1B56C4F5) >>> 0;
  return (value ^ (value >>> 17)) >>> 0;
}

export function evaluateSquirrelNoise5(seed, sampleCount = 16384) {
  const bitCounts = new Array(32).fill(0);
  const bins = new Array(16).fill(0);
  const distinct = new Set();
  const influenceCounts = Array.from({ length: 32 }, () => new Array(32).fill(0));
  for (let position = 0; position < sampleCount; position++) {
    const value = squirrelNoise5Hash(position, seed);
    distinct.add(value);
    bins[value >>> 28]++;
    for (let bit = 0; bit < 32; bit++) bitCounts[bit] += (value >>> bit) & 1;
    if (position < 256) {
      for (let inputBit = 0; inputBit < 32; inputBit++) {
        const changed = squirrelNoise5Hash((position ^ (1 << inputBit)) | 0, seed);
        const xor = (value ^ changed) >>> 0;
        for (let outputBit = 0; outputBit < 32; outputBit++)
          influenceCounts[inputBit][outputBit] += (xor >>> outputBit) & 1;
      }
    }
  }
  const expectedBin = sampleCount / bins.length;
  const chiSquared = bins.reduce((sum, observed) => sum + ((observed - expectedBin) ** 2) / expectedBin, 0);
  const influenceSampleCount = Math.min(sampleCount, 256);
  const highPaths = influenceCounts.slice(24, 32).flatMap(row => row.slice(0, 8));
  return Object.freeze({
    sampleCount, distinctCount: distinct.size, uniqueRatio: distinct.size / sampleCount,
    bins: Object.freeze(bins), chiSquared,
    bitBalance: Object.freeze(bitCounts.map(count => count / sampleCount)),
    // Mean number of flipped output bits per one-bit input perturbation (0..32).
    // Each of 32 input bits is probed for each base position; do not divide by 32 output bits.
    averageAvalancheBits: influenceCounts.flat().reduce((sum, count) => sum + count, 0) / (32 * influenceSampleCount),
    highInputLowOutputZeroPaths: highPaths.filter(count => count === 0).length,
    highInputLowOutputMeanInfluence: highPaths.reduce((sum, count) => sum + count / influenceSampleCount, 0) / highPaths.length
  });
}

export function squirrel3Keyed(seed, entityId, logicalTick, purposeId) {
  let value = squirrel3Hash(entityId, (seed ^ ENTITY_DOMAIN) >>> 0);
  value = squirrel3Hash(logicalTick, (value ^ TICK_DOMAIN) >>> 0);
  return squirrel3Hash(purposeId, (value ^ PURPOSE_DOMAIN) >>> 0);
}

export function squirrel3KeyedUnit(seed, entityId, logicalTick, purposeId) {
  return squirrel3Keyed(seed, entityId, logicalTick, purposeId) * UINT32_SCALE;
}

export function createSquirrel3Stream(seed) {
  let position = 0;
  const stableSeed = seed >>> 0;
  return Object.freeze({
    nextUInt() {
      const value = squirrel3Hash(position, stableSeed);
      position = (position + 1) >>> 0;
      return value;
    },
    get seed() { return stableSeed; },
    get position() { return position; }
  });
}

export function createSquirrel3World(seed, count = 768) {
  const stableSeed = seed >>> 0;
  return Array.from({ length: count }, (_, index) => {
    const entityId = index + 1;
    const x = (squirrel3KeyedUnit(stableSeed, entityId, 0, 1) * 2 - 1) * 86;
    const y = 1.5 + squirrel3KeyedUnit(stableSeed, entityId, 0, 2) * 26;
    const z = -8 - squirrel3KeyedUnit(stableSeed, entityId, 0, 3) * 230;
    const tint = squirrel3KeyedUnit(stableSeed, entityId, 0, 4);
    const hash = squirrel3Keyed(stableSeed, entityId, 0, 5);
    return Object.freeze({
      entityId, logicalTick: 0, purposeId: 5, hash, x, y, z,
      color: Object.freeze([
        0.30 + tint * 0.55,
        0.62 + squirrel3KeyedUnit(stableSeed, entityId, 0, 6) * 0.30,
        0.72 + squirrel3KeyedUnit(stableSeed, entityId, 0, 7) * 0.26
      ]),
      size: 2.2 + squirrel3KeyedUnit(stableSeed, entityId, 0, 8) * 4.6
    });
  });
}

export function verifyKeyedOrderIndependence(seed, count = 4096) {
  const expected = Array.from({ length: count }, (_, index) =>
    squirrel3Keyed(seed, index + 1, Math.floor(index / 97), index % 11));
  let matches = 0;
  for (let index = count - 1; index >= 0; index--) {
    const actual = squirrel3Keyed(seed, index + 1, Math.floor(index / 97), index % 11);
    if (actual === expected[index]) matches++;
  }
  return Object.freeze({ count, matches, passed: matches === count });
}

export function createSquirrel3InfluenceWorld(report) {
  if (!report || !Array.isArray(report.inputBitInfluence) || report.inputBitInfluence.length !== 32) {
    throw new TypeError("A complete 32×32 Squirrel3 input-bit influence report is required.");
  }

  return Array.from({ length: 32 * 32 }, (_, index) => {
    const inputBit = Math.floor(index / 32);
    const outputBit = index % 32;
    const flipRate = report.inputBitInfluence[inputBit][outputBit];
    const flipCount = Math.round(flipRate * report.influenceSampleCount);
    const color = flipRate === 0
      ? [0.95, 0.24, 0.22]
      : Math.abs(flipRate - 0.5) <= 0.08
        ? [0.18, 0.82, 0.72]
        : [0.94, 0.65, 0.25];
    return Object.freeze({
      entityId: index + 1, logicalTick: inputBit, purposeId: outputBit, hash: flipCount,
      inputBit, outputBit, flipRate, flipCount,
      x: (inputBit - 15.5) * 4.5, y: 1.5 + flipRate * 28, z: -12 - outputBit * 4.5,
      color: Object.freeze(color), size: 4.5
    });
  });
}
export function evaluateSquirrel3(seed, sampleCount = 65536) {
  const bitCounts = new Array(32).fill(0);
  const bins = new Array(16).fill(0);
  const distinct = new Set();
  let avalancheTotal = 0;
  let avalancheCases = 0;
  const influenceCounts = Array.from({ length: 32 }, () => new Array(32).fill(0));

  for (let position = 0; position < sampleCount; position++) {
    const value = squirrel3Hash(position, seed);
    distinct.add(value);
    bins[value >>> 28]++;
    for (let bit = 0; bit < 32; bit++) bitCounts[bit] += (value >>> bit) & 1;
    if (position < 256) {
      const baseline = value;
      for (let inputBit = 0; inputBit < 32; inputBit++) {
        const changed = squirrel3Hash((position ^ (1 << inputBit)) >>> 0, seed);
        let xor = (baseline ^ changed) >>> 0;
        let distance = 0;
        for (let outputBit = 0; outputBit < 32; outputBit++) {
          if (((xor >>> outputBit) & 1) !== 0) {
            distance++;
            influenceCounts[inputBit][outputBit]++;
          }
        }
        avalancheTotal += distance;
        avalancheCases++;
      }
    }
  }

  const expectedBin = sampleCount / bins.length;
  const chiSquared = bins.reduce((sum, observed) =>
    sum + ((observed - expectedBin) ** 2) / expectedBin, 0);

  const influenceSampleCount = Math.min(sampleCount, 256);
  const inputBitInfluence = Object.freeze(influenceCounts.map(row =>
    Object.freeze(row.map(count => count / influenceSampleCount))));
  const highInputLowOutputPaths = inputBitInfluence
    .slice(24, 32)
    .flatMap(row => row.slice(0, 8));
  const highInputLowOutputZeroPaths = highInputLowOutputPaths.filter(value => value === 0).length;

  return Object.freeze({
    sampleCount,
    distinctCount: distinct.size,
    uniqueRatio: distinct.size / sampleCount,
    bins: Object.freeze(bins),
    chiSquared,
    bitBalance: Object.freeze(bitCounts.map(count => count / sampleCount)),
    averageAvalancheBits: avalancheTotal / avalancheCases,
    influenceSampleCount,
    inputBitInfluence,
    highInputLowOutputZeroPaths,
    highInputLowOutputMeanInfluence: highInputLowOutputPaths.reduce((sum, value) => sum + value, 0) / highInputLowOutputPaths.length
  });
}
