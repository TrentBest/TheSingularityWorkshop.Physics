import test from "node:test";
import assert from "node:assert/strict";
import { describePropertyConditions } from "../material-conditions.js";

test("relative humidity is displayed as a percentage at the full fraction domain", () => {
  assert.equal(describePropertyConditions({ relativeHumidityFraction: 0 }), "Relative humidity: 0%");
  assert.equal(describePropertyConditions({ relativeHumidityFraction: 0.5 }), "Relative humidity: 50%");
  assert.equal(describePropertyConditions({ relativeHumidityFraction: 1 }), "Relative humidity: 100%");
});

test("humidity remains alongside temperature, pressure, and method conditions", () => {
  assert.equal(
    describePropertyConditions({
      temperatureKelvin: 295.372,
      pressurePascals: 101325,
      relativeHumidityFraction: 0.5,
      method: "humidity-conditioned tensile test"
    }),
    "Temperature: 295.372 K · Pressure: 101325 Pa · Relative humidity: 50% · method: humidity-conditioned tensile test"
  );
});

test("absent humidity is not invented or displayed", () => {
  assert.equal(
    describePropertyConditions({ temperatureKelvin: null, pressurePascals: null, relativeHumidityFraction: null }),
    "No additional conditions declared"
  );
});

test("fraction precision is presented without noisy trailing zeroes", () => {
  assert.equal(
    describePropertyConditions({ relativeHumidityFraction: 0.5555 }),
    "Relative humidity: 55.55%"
  );
});
