import test from "node:test";
import assert from "node:assert/strict";
import {
  squirrel3Hash,
  squirrel3Unit,
  squirrel3Keyed,
  squirrel3KeyedUnit,
  createSquirrel3Stream,
  createSquirrel3World,
  verifyKeyedOrderIndependence,
  evaluateSquirrel3,
  createSquirrel3InfluenceWorld,
  squirrelNoise5Hash,
  evaluateSquirrelNoise5
} from "../squirrel3-core.js";

test("browser parity probe matches the Physics C# golden vectors", () => {
  const vectors = [
    [0, 0, 436901570],
    [1, 0, 725778245],
    [0, 1, 3732717647],
    [123456789, 987654321, 1708007830],
    [0xffffffff, 0xffffffff, 2397536069]
  ];
  for (const [position, seed, expected] of vectors) {
    assert.equal(squirrel3Hash(position, seed), expected);
  }
});

test("hash arithmetic wraps explicitly to unsigned 32-bit values", () => {
  assert.equal(squirrel3Hash(-1, -1), 2397536069);
  assert.ok(Number.isInteger(squirrel3Hash(0xffffffff, 0xffffffff)));
  assert.ok(squirrel3Hash(0xffffffff, 0xffffffff) >= 0);
  assert.ok(squirrel3Hash(0xffffffff, 0xffffffff) <= 0xffffffff);
});

test("unit samples use the half-open interval", () => {
  for (let position = 0; position < 10000; position++) {
    const value = squirrel3Unit(position, 2026);
    assert.ok(value >= 0 && value < 1);
  }
});

test("keyed samples are repeatable and purpose-separated for the fixture key", () => {
  const first = squirrel3Keyed(17, 42, 1001, 3);
  assert.equal(squirrel3Keyed(17, 42, 1001, 3), first);
  assert.notEqual(squirrel3Keyed(17, 42, 1001, 4), first);
  assert.ok(squirrel3KeyedUnit(17, 42, 1001, 3) >= 0);
  assert.ok(squirrel3KeyedUnit(17, 42, 1001, 3) < 1);
});

test("sequential stream is the hash at its current position", () => {
  const stream = createSquirrel3Stream(42);
  assert.equal(stream.seed, 42);
  for (let position = 0; position < 1024; position++) {
    assert.equal(stream.nextUInt(), squirrel3Hash(position, 42));
    assert.equal(stream.position, position + 1);
  }
});

test("keyed results survive reverse evaluation order", () => {
  assert.deepEqual(verifyKeyedOrderIndependence(123, 20000), {
    count: 20000, matches: 20000, passed: true
  });
});

test("procedural point field is repeatable and keyed by stable entity identity", () => {
  const first = createSquirrel3World(12345, 128);
  const second = createSquirrel3World(12345, 128);
  const otherSeed = createSquirrel3World(12346, 128);
  assert.deepEqual(first, second);
  assert.notDeepEqual(first, otherSeed);
  assert.equal(new Set(first.map(point => point.entityId)).size, 128);
});

test("diagnostic reports measured samples without asserting cryptographic quality", () => {
  const report = evaluateSquirrel3(12345, 4096);
  assert.equal(report.sampleCount, 4096);
  assert.ok(report.distinctCount > 4000);
  assert.equal(report.bins.length, 16);
  assert.equal(report.bitBalance.length, 32);
  assert.equal(report.bins.reduce((sum, count) => sum + count, 0), report.sampleCount);
  assert.ok(report.bitBalance.every(value => value >= 0 && value <= 1));
  assert.ok(report.uniqueRatio > 0 && report.uniqueRatio <= 1);
  assert.ok(Number.isFinite(report.chiSquared));
  assert.ok(Number.isFinite(report.averageAvalancheBits));
  assert.ok(report.averageAvalancheBits > 8 && report.averageAvalancheBits < 24);
});

test("high input bits 24-31 do not influence low output bits 0-7 in Squirrel3", () => {
  for (const seed of [0, 12345, 0xffffffff]) {
    const report = evaluateSquirrel3(seed, 4096);
    assert.equal(report.influenceSampleCount, 256);
    assert.equal(report.inputBitInfluence.length, 32);
    assert.ok(report.inputBitInfluence.every(row => row.length === 32));
    assert.equal(report.highInputLowOutputZeroPaths, 64);
    assert.equal(report.highInputLowOutputMeanInfluence, 0);
  }
});

test("input-bit influence matrix is reproducible and maps to 32 by 32 bit pairs", () => {
  const first = evaluateSquirrel3(2026, 1024);
  const second = evaluateSquirrel3(2026, 1024);
  assert.deepEqual(first.inputBitInfluence, second.inputBitInfluence);
  assert.equal(first.inputBitInfluence.flat().length, 1024);
  assert.ok(first.inputBitInfluence.flat().every(value => value >= 0 && value <= 1));
});

test("bit-influence matrix maps to a reproducible 3D field of all 1024 bit pairs", () => {
  const report = evaluateSquirrel3(12345, 4096);
  const first = createSquirrel3InfluenceWorld(report);
  const second = createSquirrel3InfluenceWorld(report);
  assert.equal(first.length, 1024);
  assert.deepEqual(first, second);
  assert.equal(new Set(first.map(point => point.entityId)).size, 1024);
  const highToLow = first.find(point => point.inputBit === 30 && point.outputBit === 0);
  assert.equal(highToLow.flipRate, 0);
  assert.equal(highToLow.flipCount, 0);
  assert.equal(highToLow.y, 1.5);
  assert.equal(highToLow.x, (30 - 15.5) * 4.5);
  assert.equal(highToLow.z, -12);
});


test("browser SquirrelNoise5 parity probe matches the C# reference vectors", () => {
  const vectors = [
    [0, 0, 377036288],
    [1, 0, 3365260061],
    [-1, 0, 4210126164],
    [0, 1, 603375697],
    [123456789, 987654321, 2059660646],
    [-2147483648, 0, 1738329363],
    [2147483647, 0, 2814593866],
    [-1, 0xffffffff, 3198444886],
    [2147483647, 0xffffffff, 379037034]
  ];
  for (const [position, seed, expected] of vectors) {
    assert.equal(squirrelNoise5Hash(position, seed), expected);
  }
});

test("SquirrelNoise5 browser probe preserves signed int32 position boundaries", () => {
  assert.equal(squirrelNoise5Hash(-1, 0), 4210126164);
  assert.equal(squirrelNoise5Hash(-2147483648, 0), 1738329363);
  assert.equal(squirrelNoise5Hash(2147483647, 0), 2814593866);
  assert.equal(squirrelNoise5Hash(0xffffffff, 0), squirrelNoise5Hash(-1, 0));
});

test("SquirrelNoise5 diagnostics are reproducible and expose comparable measures", () => {
  const first = evaluateSquirrelNoise5(12345, 4096);
  const second = evaluateSquirrelNoise5(12345, 4096);
  assert.deepEqual(first, second);
  assert.equal(first.sampleCount, 4096);
  assert.ok(first.distinctCount > 4000);
  assert.equal(first.bins.length, 16);
  assert.equal(first.bitBalance.length, 32);
  assert.equal(first.bins.reduce((sum, count) => sum + count, 0), first.sampleCount);
  assert.ok(first.bitBalance.every(value => value >= 0 && value <= 1));
  assert.ok(Number.isFinite(first.chiSquared));
  assert.ok(Number.isFinite(first.averageAvalancheBits));
  assert.ok(first.averageAvalancheBits > 8 && first.averageAvalancheBits < 24);
  assert.ok(first.highInputLowOutputZeroPaths >= 0 && first.highInputLowOutputZeroPaths <= 64);
});
