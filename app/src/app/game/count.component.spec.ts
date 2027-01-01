import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { CountScreen } from '../api/types';
import { createExampleCount } from '../testing/example-factories';
import { useWideFont } from '../testing/page';
import { CountComponent } from './count.component';

describe('CountComponent', () => {
  let fixture: ComponentFixture<CountComponent>;

  async function show(count: Partial<CountScreen>): Promise<void> {
    fixture.componentRef.setInput('count', createExampleCount(count));
    await fixture.whenStable();
  }

  beforeEach(() => {
    fixture = TestBed.createComponent(CountComponent);
  });

  it('should show the card points, ours first, and say in words whose they are', async () => {
    await show({ cardPoints: { us: 43, them: 12 } });

    await expect.element(page.getByText('43 : 12')).toBeVisible();
    await expect.element(page.getByRole('img', { name: 'Kartenpunkte: Wir 43, Gegner 12' })).toMatchTextContent('Kartenpunkte 43 : 12');
  });

  it.each([9, 4, 0])('should show how many trumps are left, down to the last one (%i)', async (trumpsLeft) => {
    await show({ trumpsLeft });

    await expect.element(page.getByText('Trümpfe übrig').element().parentElement).toMatchTextContent(`Trümpfe übrig ${trumpsLeft}`);
  });

  it('should be silent about trumps where there are none', async () => {
    await show({ trumpsLeft: null });

    await expect.element(page.getByText('Kartenpunkte')).toBeVisible();
    expect(page.getByText('Trümpfe übrig').elements()).toEqual([]);
  });

  it('should not move the trumps when the points grow, whatever the font', async () => {
    const left = (): number => page.getByText('Trümpfe übrig').element().getBoundingClientRect().left;
    useWideFont();

    await show({ cardPoints: { us: 0, them: 0 } });
    const atFirst: number = left();
    await show({ cardPoints: { us: 104, them: 53 } });

    expect(left()).toBe(atFirst);
  });
});
