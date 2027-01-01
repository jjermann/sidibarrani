import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { Place, TrickCard } from '../api/types';
import { createExampleTrick } from '../testing/example-factories';
import { reachableWidth } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { TrickComponent } from './trick.component';

/** The felt decides how large the cards are, so the spec brings one. */
@Component({
  selector: 'app-felt',
  imports: [TrickComponent],
  template: `<main [style]="felt"><app-trick [cards]="cards" [names]="names" /></main>`,
})
class FeltComponent {
  public felt: string = '';
  public cards: TrickCard[] = createExampleTrick();
  public names: Record<Place, string> = { Me: 'dir', Right: 'Trudi', Partner: 'Ueli', Left: 'Heidi' };
}

describe('TrickComponent', () => {
  let fixture: ComponentFixture<FeltComponent>;

  async function layOn(width: number, height: number): Promise<void> {
    fixture.componentInstance.felt = `display: block; position: relative; container-type: size; width: ${width}px; height: ${height}px`;
    fixture.detectChanges();
    await Promise.all(document.getAnimations().map((animation: Animation) => animation.finished));
  }

  function box(name: string): DOMRect {
    return page
      .getByRole('img', { name: new RegExp(`^${name} von`) })
      .element()
      .getBoundingClientRect();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(FeltComponent);
  });

  it.each([
    { felt: 'a phone', width: 393, height: 417 },
    { felt: 'a phone on its side', width: 367, height: 176 },
    { felt: 'a computer', width: 900, height: 500 },
  ])('should fit a full trick on the felt of $felt', async ({ width, height }) => {
    await layOn(width, height);

    const felt: DOMRect = page.getByRole('main').element().getBoundingClientRect();
    expect(box('Herz König').top).toBeGreaterThanOrEqual(felt.top);
    expect(box('Herz 10').bottom).toBeLessThanOrEqual(felt.bottom);
  });

  it.each<{ winner: Place; to: string }>([
    { winner: 'Left', to: '-50cqw 0' },
    { winner: 'Me', to: '0 50cqh' },
  ])('should send all cards to $winner when that seat has won them', async ({ winner, to }) => {
    fixture.componentInstance.cards = createExampleTrick(winner);
    await layOn(393, 417);

    const ways: string[] = [...document.querySelectorAll('app-playing-card')].map((card: Element) =>
      getComputedStyle(card).getPropertyValue('--to').trim(),
    );

    expect(ways).toEqual([to, to, to, to]);
  });

  it('should show each card at the side of its player, the own one uncovered', async () => {
    await layOn(393, 417);

    const own: DOMRect = box('Herz 10');
    expect(box('Herz 7').left).toBeGreaterThan(own.left);
    expect(box('Herz Ass').left).toBeLessThan(own.left);
    expect(box('Herz König').top).toBeLessThan(own.top);
    expect(reachableWidth(page.getByRole('img', { name: 'Herz 10 von dir' }).element())).toBe(Math.floor(own.width));
  });

  it('should lay the cards next to each other and larger where the felt is wide and low', async () => {
    await layOn(734, 187);

    const cards: DOMRect[] = ['Herz Ass', 'Herz König', 'Herz 10', 'Herz 7'].map(box);
    expect(cards.map((card: DOMRect) => card.left)).toEqual(cards.map((card: DOMRect) => card.left).toSorted((a, b) => a - b));
    expect(cards.slice(1).every((card: DOMRect, i: number) => card.left >= cards[i]!.right)).toBe(true);
    expect(cards[0]!.width).toBeGreaterThan(70);
  });
});
