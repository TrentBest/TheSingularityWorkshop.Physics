#!/usr/bin/env python3
"""Validate a source-generated coupled surface-combustion run record."""
from __future__ import annotations

import json
import math
import os
import sys
from pathlib import Path


def require(condition: bool, message: str) -> None:
    if not condition:
        raise AssertionError(message)


def main() -> int:
    if len(sys.argv) != 2:
        print("Usage: validate_surface_combustion_run_record.py <record.json>", file=sys.stderr)
        return 2

    record = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
    require(record["schemaVersion"] == 1, "unsupported schema")
    require(record["modelId"] == "combustion.coupled-surface-conduction-and-oxygen-limited-reaction", "wrong model")
    require(record["status"] == "computed-from-physics-model", "record is not model-generated")
    expected_revision = os.environ.get("PHYSICS_SOURCE_REVISION") or os.environ.get("GITHUB_SHA")
    if expected_revision:
        require(record["provenance"]["sourceRevision"] == expected_revision, "source revision mismatch")

    result = record["result"]
    accounting = record["accounting"]
    validation = record["validation"]
    cells = {cell["cellId"]: cell for cell in result["combustion"]["cells"]}
    require(set(cells) == {"hot-source", "receiving-cell"}, "unexpected cell identities")
    require(len(result["thermalTransport"]["transfers"]) == 1, "expected one explicit conductive transfer")
    require(cells["receiving-cell"]["initialTemperatureKelvin"] >= 305.0, "receiving cell did not reach ignition threshold")
    require(cells["receiving-cell"]["fuelConsumedKilograms"] > 0.0, "receiving cell did not react")
    require(cells["hot-source"]["fuelConsumedKilograms"] == 0.0, "source cell reacted despite its higher threshold")
    require(math.isclose(accounting["fuelConsumedKilograms"], 0.02, rel_tol=0, abs_tol=1e-12),
            "fuel consumption differs from the declared rate-limited fixture")
    require(math.isclose(accounting["oxygenConsumedKilograms"], 0.02, rel_tol=0, abs_tol=1e-12),
            "oxygen consumption differs from the declared stoichiometric fixture")
    require(math.isclose(accounting["heatReleasedJoules"], 20.0, rel_tol=0, abs_tol=1e-10),
            "heat release differs from the declared fixture")
    for key in (
        "allFinalCellsValid",
        "receivingCellCrossedIgnitionThreshold",
        "receivingCellConsumedFuel",
        "sourceCellDidNotReactBelowItsDeclaredThreshold",
        "fuelBalanceWithinTolerance",
        "oxygenBalanceWithinTolerance",
        "conductionEnergyWithinTolerance",
        "heatBalanceWithinTolerance",
    ):
        require(validation[key], f"model validation failed: {key}")
    for key in ("fuelResidualKilograms", "oxygenResidualKilograms"):
        require(math.isfinite(accounting[key]) and abs(accounting[key]) <= 1e-12, f"invalid {key}")
    for key in ("heatResidualJoules", "conductionResidualJoules"):
        require(math.isfinite(accounting[key]) and abs(accounting[key]) <= 1e-9, f"invalid {key}")
    require(record["provenance"]["deterministicScenario"] is True, "scenario must be deterministic")
    require(any("illustrative" in item.lower() for item in record["assumptions"]), "illustrative inputs not disclosed")
    require(len(record["limitations"]) >= 4, "model limitations are incomplete")
    print(
        "Verified coupled conduction/ignition/reaction with fuel, oxygen, conduction, "
        "and thermal-energy accounting; all declared inputs remain illustrative."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
