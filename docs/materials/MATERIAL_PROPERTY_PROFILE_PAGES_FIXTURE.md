# Material property profile — Pages specimen fixture

The Physics Observatory material evidence instrument demonstrates the implemented `MaterialDefinition`, `PropertyValueRecord`, and `MaterialPropertyProfile` contracts without implying that a material database or constitutive solver exists.

## Source of truth

`tools/MaterialPropertyProfileGenerator` constructs the specimen and facts using the public Physics types, validates them through `MaterialPropertyProfile`, and serializes the resulting profile. The canonical artifact is `docs/materials/fictional-ceramosteel.profile.json`; the Pages copy is `site/data/ceramosteel.material-profile.json`. Pages CI regenerates the artifact and requires both copies to match.

## Specimen and evidence classification

`Ceramosteel` is an explicitly fictional `MaterialIdentityKind.Fictional` identity with `PropertyEvidenceStatus.Illustrative`. Its `illustrative.demo-index` is a display-contract example, not a physical property and not an engineering quantity. The `thermal.conductivity` fact is `Unknown`, with null bounds and a `not-reported` unit marker. It is not represented as zero.

Both facts retain explicit conditions, source identity/version/reference, license marker, and `PropertyEvidenceClass.Illustrative`. The source URI is intentionally fictional and is not a citation to empirical material data.

## What the instrument proves

- The profile is created by the real Physics types and validated by their constructors.
- Material identity and profile versions are displayed separately.
- A visitor can select a fact and inspect its availability, conditions, uncertainty, evidence class, and provenance.
- Unknown remains unknown and no value is fabricated by the client.

## What it does not prove

This is not a real material dataset, materials database, condition matcher, interpolation/estimation service, mixture calculator, stress/deformation/failure solver, thermal-performance model, or fabrication-performance contract. No engineering decisions should be based on the illustrative specimen.

StoryBuilder remains the owner of canonical authored scene/beat structure. This instrument is a destination inside the existing Physics Observatory and owns no parallel narrative timeline.
