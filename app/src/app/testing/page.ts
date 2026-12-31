import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { onTestFinished, vi } from 'vitest';
import { Locator, page } from 'vitest/browser';

const POLL_MS: number = 5;
/** The size of the window a spec finds. */
const WINDOW: [number, number] = [414, 896];

/**
 * Presses what a person would find, once it is there and enabled, and lets the page follow. A click in the document instead
 * of `userEvent.click`: that one waits for the browser and only pays where the pointer itself is under test.
 */
export async function press(locator: Locator): Promise<void> {
  const element: Element = await vi.waitFor(
    () => {
      const found: Element = locator.element();

      if (found.matches(':disabled')) {
        throw new Error(`${locator.selector} is disabled.`);
      }

      return found;
    },
    { interval: POLL_MS },
  );

  (element as HTMLElement).click();
  await settle();
}

export function settle(): Promise<void> {
  return TestBed.inject(ApplicationRef).whenStable();
}

/** Shows a component at the size of a screen, as wide as the window. */
export async function useScreen(width: number, height: number): Promise<void> {
  await page.viewport(width, height);
  onTestFinished(async () => page.viewport(...WINDOW));
}

/** How many pixels of an element, across its middle, really take the finger: what lies on top does not count. */
export function reachableWidth(element: Element): number {
  const box: DOMRect = element.getBoundingClientRect();
  const columns: number[] = Array.from({ length: Math.floor(box.width) }, (_: unknown, index: number) => box.left + index);

  return columns.filter((x: number) => element.contains(document.elementFromPoint(x, box.top + box.height / 2))).length;
}
