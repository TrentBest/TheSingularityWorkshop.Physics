# Wheel/Rail Longitudinal Extent Contract V1

`WheelRailLongitudinalExtent` represents an explicit, finite, positive-length interval on the track-local longitudinal axis. Both endpoints are inclusive and expressed in metres. The constructor rejects non-finite endpoints and zero or negative length.

`WheelRailLongitudinalExtentRelationshipQuery` classifies two intervals using exact represented-coordinate comparisons:

- `Separated`: a positive gap exists.
- `BoundaryTouching`: the intervals share exactly one endpoint.
- `InteriorOverlap`: the intervals share a positive-length span, including coincident intervals and strict containment.

This is interval topology only. An overlap does not prove that two material regions occupy compatible cross-sections, that their 3D solids intersect, or that physical contact exists. It does not calculate contact points or patches, normal loads, forces, friction, support, or derailment response.

The existing `WheelRailMaterialRegionRelationshipQuery` remains a same-longitudinal-station 2D cross-section query. This V1 contract does not extend a 2D polygon into a 3D solid or silently change that query's station semantics. A later bounded-contact implementation must explicitly combine longitudinal bounds with independently justified cross-section/solid geometry and validation.
