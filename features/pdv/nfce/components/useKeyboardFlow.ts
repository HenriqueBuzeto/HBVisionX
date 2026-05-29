"use client";

import { useCallback, useEffect, useMemo, useRef } from "react";
import type { KeyboardEvent as ReactKeyboardEvent } from "react";

type Focusable = HTMLElement & { disabled?: boolean; readOnly?: boolean };

function isFocusable(el: Focusable | null) {
  if (!el) return false;
  if (typeof el.disabled === "boolean" && el.disabled) return false;
  if (typeof el.getAttribute === "function" && el.getAttribute("aria-disabled") === "true") {
    return false;
  }
  return true;
}

export function useKeyboardFlow() {
  const containerRef = useRef<HTMLDivElement | null>(null);

  const getOrdered = useCallback(() => {
    const root = containerRef.current;
    if (!root) return [] as Focusable[];
    const nodes = Array.from(root.querySelectorAll<Focusable>("[data-flow]"));
    nodes.sort((a, b) => {
      const ai = Number.parseInt(a.getAttribute("data-flow") || "0", 10);
      const bi = Number.parseInt(b.getAttribute("data-flow") || "0", 10);
      return ai - bi;
    });
    return nodes.filter(isFocusable);
  }, []);

  const focusFirst = useCallback(() => {
    const ordered = getOrdered();
    ordered[0]?.focus();
  }, [getOrdered]);

  const focusNext = useCallback(
    (current?: Focusable | null) => {
      const ordered = getOrdered();
      if (ordered.length === 0) return;
      const active = current ?? (document.activeElement as Focusable | null);
      const idx = ordered.findIndex((n) => n === active);
      const next = ordered[Math.min(ordered.length - 1, Math.max(0, idx + 1))];
      next?.focus();
    },
    [getOrdered]
  );

  const focusPrev = useCallback(
    (current?: Focusable | null) => {
      const ordered = getOrdered();
      if (ordered.length === 0) return;
      const active = current ?? (document.activeElement as Focusable | null);
      const idx = ordered.findIndex((n) => n === active);
      const prev = ordered[Math.max(0, idx - 1)];
      prev?.focus();
    },
    [getOrdered]
  );

  const onKeyDown = useCallback(
    (e: ReactKeyboardEvent) => {
      if (e.key !== "Enter") return;
      const target = e.target as Focusable | null;
      const tag = target?.tagName?.toLowerCase();
      const isTextArea = tag === "textarea";
      if (isTextArea) return;
      e.preventDefault();
      if (e.shiftKey) focusPrev(target);
      else focusNext(target);
    },
    [focusNext, focusPrev]
  );

  // Quando abrir modal e renderizar, foco inicial
  useEffect(() => {
    const id = window.setTimeout(() => focusFirst(), 0);
    return () => window.clearTimeout(id);
  }, [focusFirst]);

  return useMemo(
    () => ({
      containerRef,
      onKeyDown,
      focusFirst,
      focusNext,
      focusPrev
    }),
    [focusFirst, focusNext, focusPrev, onKeyDown]
  );
}

