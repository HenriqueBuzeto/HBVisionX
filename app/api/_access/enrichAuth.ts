import type { AuthUserContext } from "@/features/registry/security/permissions";
import { getProfile, getUserPermissionOverrides, getUserProfiles, listProfiles } from "./storage";

export async function enrichAuthWithAccess(auth: AuthUserContext): Promise<AuthUserContext> {
  const [userProfiles, overrides, profiles] = await Promise.all([
    getUserProfiles(auth.userId),
    getUserPermissionOverrides(auth.userId),
    listProfiles()
  ]);

  const profileById = new Map(profiles.map((p) => [p.id, p] as const));

  const profilePerms = userProfiles.profileIds
    .map((id) => profileById.get(id))
    .filter(Boolean)
    .filter((p) => p!.status === "active")
    .flatMap((p) => p!.permissionKeys);

  const extraPermissions = [...profilePerms, ...(overrides.allow ?? [])];
  const deniedPermissions = overrides.deny ?? [];

  return {
    ...auth,
    extraPermissions,
    deniedPermissions
  };
}
