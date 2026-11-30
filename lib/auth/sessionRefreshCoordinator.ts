import { createHash } from "node:crypto";

// Only requests presenting the same refresh credential may share an in-flight
// refresh. The result is never stored globally after the operation settles.
export class SessionRefreshCoordinator<T> {
  private readonly pending = new Map<string, Promise<T>>();

  run(refreshToken: string, operation: () => Promise<T>): Promise<T> {
    if (!refreshToken) return Promise.reject(new Error("Missing refresh credential"));
    const key = createHash("sha256").update(refreshToken).digest("hex");
    const existing = this.pending.get(key);
    if (existing) return existing;

    const promise = Promise.resolve().then(operation).finally(() => {
      this.pending.delete(key);
    });
    this.pending.set(key, promise);
    return promise;
  }
}
