import { ComponentFixture, TestBed } from '@angular/core/testing';
import { GameType } from '../api/types';
import { TypeIconComponent } from './type-icon.component';

const RED: string = 'rgb(200, 16, 46)';
const INK: string = 'rgb(29, 35, 32)';

describe('TypeIconComponent', () => {
  it.each<{ type: GameType; colour: string }>([
    { type: 'Hearts', colour: RED },
    { type: 'Diamonds', colour: RED },
    { type: 'Spades', colour: INK },
    { type: 'Clubs', colour: INK },
    { type: 'Obenabe', colour: INK },
  ])('should draw $type in $colour', async ({ type, colour }) => {
    const fixture: ComponentFixture<TypeIconComponent> = TestBed.createComponent(TypeIconComponent);
    fixture.componentRef.setInput('type', type);
    await fixture.whenStable();

    const drawing: Element = (fixture.nativeElement as HTMLElement).querySelector('svg')!;

    expect(getComputedStyle(drawing).fill).toBe(colour);
  });

  it('should draw every game type differently', async () => {
    const shapes: Set<string | null> = new Set<string | null>();

    for (const type of ['Hearts', 'Spades', 'Diamonds', 'Clubs', 'Obenabe', 'Undenufe']) {
      const fixture: ComponentFixture<TypeIconComponent> = TestBed.createComponent(TypeIconComponent);
      fixture.componentRef.setInput('type', type);
      await fixture.whenStable();
      shapes.add((fixture.nativeElement as HTMLElement).querySelector('path')!.getAttribute('d'));
    }

    expect(shapes.size).toBe(6);
  });
});
