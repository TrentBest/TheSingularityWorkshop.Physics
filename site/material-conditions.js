/**
 * Formats declared material-property conditions for evidence inspection.
 * Values are presented as recorded; this helper does not match, convert, or infer conditions.
 */
export function describePropertyConditions(conditions) {
  const parts = [];
  if (conditions.temperatureKelvin != null) parts.push("Temperature: " + conditions.temperatureKelvin + " K");
  if (conditions.pressurePascals != null) parts.push("Pressure: " + conditions.pressurePascals + " Pa");
  if (conditions.relativeHumidityFraction != null) {
    const percent = Number((conditions.relativeHumidityFraction * 100).toFixed(2));
    parts.push("Relative humidity: " + percent + "%");
  }
  ["phase", "composition", "method", "notes"].forEach(key => {
    if (conditions[key]) parts.push(key + ": " + conditions[key]);
  });
  return parts.length ? parts.join(" · ") : "No additional conditions declared";
}
