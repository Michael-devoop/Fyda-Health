/** The API puts the consent request id at the start of the OAuth state: `<32 hex>.<random>`. */
export function requestIdFromState(state: string): string | undefined {
  const match = /^([0-9a-f]{8})([0-9a-f]{4})([0-9a-f]{4})([0-9a-f]{4})([0-9a-f]{12})\./.exec(state)
  return match ? match.slice(1).join('-') : undefined
}
