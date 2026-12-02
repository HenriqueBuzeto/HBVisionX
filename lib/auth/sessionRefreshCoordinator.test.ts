import { describe, it, expect, vi } from "vitest";
import { SessionRefreshCoordinator } from "./sessionRefreshCoordinator";

describe("P0 session refresh isolation", () => {
  it("does not share credentials across two concurrent sessions", async () => {
    const coordinator = new SessionRefreshCoordinator<string>();
    let resolveA!: (value: string) => void;
    const sessionA = coordinator.run("refresh-a", () => new Promise(resolve => { resolveA = resolve; }));
    const sessionB = coordinator.run("refresh-b", async () => "access-b");
    await expect(sessionB).resolves.toBe("access-b");
    resolveA("access-a");
    await expect(sessionA).resolves.toBe("access-a");
  });

  it("deduplicates concurrent refreshes only for the same credential", async () => {
    const coordinator = new SessionRefreshCoordinator<string>();
    const operation = vi.fn(async () => "access-a");
    const a = coordinator.run("refresh-a", operation);
    const b = coordinator.run("refresh-a", operation);
    await expect(Promise.all([a, b])).resolves.toEqual(["access-a", "access-a"]);
    expect(operation).toHaveBeenCalledTimes(1);
  });

  it("does not reuse a settled or failed result", async () => {
    const coordinator = new SessionRefreshCoordinator<string>();
    await expect(coordinator.run("refresh-a", async () => { throw new Error("failed"); })).rejects.toThrow("failed");
    await expect(coordinator.run("refresh-a", async () => "new")).resolves.toBe("new");
    await expect(coordinator.run("refresh-a", async () => "newer")).resolves.toBe("newer");
  });
});
