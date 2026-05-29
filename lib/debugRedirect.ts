export function debugRedirect(
  reason: string,
  target: string,
  context: {
    pathname?: string;
    authStatus?: "loading" | "authenticated" | "unauthenticated";
    hasUser?: boolean;
    permissionsLoaded?: boolean;
    permissionsCount?: number;
    billingStatus?: string;
    onboardingStatus?: string;
  }
) {
  console.log("[REDIRECT_DEBUG]", {
    reason,
    target,
    pathname: context.pathname,
    authStatus: context.authStatus,
    hasUser: context.hasUser,
    permissionsLoaded: context.permissionsLoaded,
    permissionsCount: context.permissionsCount,
    billingStatus: context.billingStatus,
    onboardingStatus: context.onboardingStatus,
    timestamp: new Date().toISOString()
  });
}
