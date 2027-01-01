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

/** Letters as wide as those on the computers of GitHub: a phone that chooses wide ones has to do with the same room. */
export function useWideFont(): void {
  document.documentElement.style.fontFamily = "Verdana, 'DejaVu Sans'";
  onTestFinished(() => {
    document.documentElement.style.fontFamily = '';
  });
}

/** Which of these elements, by their names, lie on each other, and which are not wholly on the screen. */
export function overlapping(elements: Record<string, Element>): string[] {
  const boxes: [string, DOMRect][] = Object.entries(elements).map(([name, element]) => [name, element.getBoundingClientRect()]);

  return boxes.flatMap(([name, box], index) => [
    ...(box.width > 0 && box.left >= 0 && box.right <= innerWidth ? [] : [`${name} beyond the screen`]),
    ...boxes
      .slice(index + 1)
      .filter(([, other]) => box.left < other.right && other.left < box.right && box.top < other.bottom && other.top < box.bottom)
      .map(([other]) => `${name} on ${other}`),
  ]);
}

/** Whether an element shows all of a part of it, instead of cutting it off. */
export function isWithin(part: Range, element: Element): boolean {
  const inner: DOMRect = part.getBoundingClientRect();
  const outer: DOMRect = element.getBoundingClientRect();

  return inner.left >= outer.left && inner.right <= outer.right && inner.top >= outer.top && inner.bottom <= outer.bottom;
}

/** How many pixels of an element, across its middle, really take the finger: what lies on top does not count. */
export function reachableWidth(element: Element): number {
  const box: DOMRect = element.getBoundingClientRect();
  const columns: number[] = Array.from({ length: Math.floor(box.width) }, (_: unknown, index: number) => box.left + index);

  return columns.filter((x: number) => element.contains(document.elementFromPoint(x, box.top + box.height / 2))).length;
}
