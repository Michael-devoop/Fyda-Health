import {
  FACILITY_TYPES,
  isRole,
  type FacilityType,
  type Role,
} from './roles'

export interface AccessTokenClaims {
  role: Role | null
  roles: Role[]
  facilityType: FacilityType | null
  facilityId: string | null
  facilityName: string | null
  fullName: string | null
  expiresAt: string | null
}

type JwtPayload = Record<string, unknown>

function decodeBase64Url(value: string): string | null {
  try {
    const base64 = value.replace(/-/g, '+').replace(/_/g, '/')
    const padded = base64.padEnd(Math.ceil(base64.length / 4) * 4, '=')
    const binary = atob(padded)
    const bytes = Uint8Array.from(binary, (character) =>
      character.charCodeAt(0),
    )
    return typeof TextDecoder === 'undefined'
      ? binary
      : new TextDecoder().decode(bytes)
  } catch {
    return null
  }
}

function decodePayload(token: string): JwtPayload | null {
  const parts = token.split('.')
  if (parts.length !== 3) return null

  const decoded = decodeBase64Url(parts[1])
  if (!decoded) return null

  try {
    const payload: unknown = JSON.parse(decoded)
    return payload && typeof payload === 'object' && !Array.isArray(payload)
      ? (payload as JwtPayload)
      : null
  } catch {
    return null
  }
}

function readString(...values: unknown[]): string | null {
  for (const value of values) {
    if (typeof value === 'string' && value.length > 0) return value
  }
  return null
}

function readRoles(payload: JwtPayload): Role[] {
  const roles: Role[] = []
  const candidates = [payload.role, payload.roles]

  for (const candidate of candidates) {
    const values = Array.isArray(candidate) ? candidate : [candidate]
    for (const value of values) {
      if (isRole(value) && !roles.includes(value)) {
        roles.push(value)
      }
    }
  }

  return roles
}

function readFacilityType(payload: JwtPayload): FacilityType | null {
  const value = payload.facility_type ?? payload.facilityType
  return typeof value === 'string' &&
    (Object.values(FACILITY_TYPES) as string[]).includes(value)
    ? (value as FacilityType)
    : null
}

function readExpiresAt(payload: JwtPayload): string | null {
  if (typeof payload.exp === 'number' && Number.isFinite(payload.exp)) {
    return new Date(payload.exp * 1000).toISOString()
  }
  return null
}

export function decodeAccessToken(
  accessToken: string | null | undefined,
): AccessTokenClaims {
  const payload = accessToken ? decodePayload(accessToken) : null
  const roles = payload ? readRoles(payload) : []

  return {
    role: roles[0] ?? null,
    roles,
    facilityType: payload ? readFacilityType(payload) : null,
    facilityId: payload
      ? readString(payload.facility_id, payload.facilityId)
      : null,
    facilityName: payload
      ? readString(payload.facility_name, payload.facilityName)
      : null,
    fullName: payload
      ? readString(payload.name, payload.full_name, payload.fullName)
      : null,
    expiresAt: payload ? readExpiresAt(payload) : null,
  }
}
