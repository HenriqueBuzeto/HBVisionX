import * as Sentry from "@sentry/nextjs";

Sentry.init({
  dsn: process.env.NEXT_PUBLIC_SENTRY_DSN || "https://public@sentry.example.com/1",
  tracesSampleRate: 1.0,
  debug: false,
  ignoreErrors: [
    "AbortError",
    "CancelError",
    "ResizeObserver loop limit exceeded",
    "NavigationDuplicated"
  ]
});
