export function describeWeightChange(
  goalType: string | null | undefined,
  earlierKg: number | null | undefined,
  laterKg: number | null | undefined,
): string {
  if (earlierKg == null || laterKg == null || earlierKg <= 0 || laterKg <= 0) {
    return 'Not enough logged weight to compare.'
  }
  const delta = laterKg - earlierKg
  const change =
    delta === 0
      ? 'Weight is unchanged between these recorded weigh-ins.'
      : `Weight changed by ${delta > 0 ? '+' : ''}${delta.toFixed(1)} kg.`
  const goal = (goalType ?? '').trim().toLowerCase()
  if (goal.includes('loss') || goal.includes('fat')) {
    if (delta < 0) return `${change} This moves toward the assigned weight-loss goal.`
    if (delta > 0) return `${change} This moves away from the assigned weight-loss goal.`
    return change
  }
  if (goal.includes('gain') || goal.includes('muscle')) {
    if (delta > 0) return `${change} This moves toward the assigned weight-gain goal.`
    if (delta < 0) return `${change} This moves away from the assigned weight-gain goal.`
    return change
  }
  return `${change} No goal interpretation is applied.`
}

export function formatMeasured(value: number | null | undefined, unit: string): string {
  if (value == null) return '—'
  return `${value} ${unit}`
}
