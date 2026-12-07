import { describe, it, expect } from "vitest";
import { validateBffCsrf } from "@/app/api/_proxy/backendFetch";

describe("BFF CSRF Protection (Gate 01D)", () => {
  it("allows safe GET requests regardless of headers", () => {
    const h = new Headers({ origin: "https://evil.example", host: "app.hbvisionx.com" });
    expect(validateBffCsrf("GET", h)).toEqual({ ok: true });
  });

  it("rejects cross-origin POST requests with csrf_origin_mismatch", () => {
    const h = new Headers({ origin: "https://evil.example", host: "app.hbvisionx.com" });
    const res = validateBffCsrf("POST", h);
    expect(res.ok).toBe(false);
    if (!res.ok) expect(res.code).toBe("csrf_origin_mismatch");
  });

  it("rejects state-changing requests with mismatched X-XSRF-TOKEN vs cookie", () => {
    const h = new Headers({
      origin: "https://app.hbvisionx.com",
      host: "app.hbvisionx.com",
      cookie: "XSRF-TOKEN=valid_token_123",
      "x-xsrf-token": "tampered_token_999"
    });
    const res = validateBffCsrf("POST", h);
    expect(res.ok).toBe(false);
    if (!res.ok) expect(res.code).toBe("csrf_token_mismatch");
  });

  it("allows same-origin POST with matching X-XSRF-TOKEN double-submit cookie", () => {
    const h = new Headers({
      origin: "https://app.hbvisionx.com",
      host: "app.hbvisionx.com",
      cookie: "access_token=abc; XSRF-TOKEN=valid_token_123",
      "x-xsrf-token": "valid_token_123"
    });
    expect(validateBffCsrf("POST", h)).toEqual({ ok: true });
  });
});
