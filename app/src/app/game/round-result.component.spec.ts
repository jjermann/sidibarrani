import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { ContractScreen, ResultScreen } from '../api/types';
import { createExampleContract, createExampleResult } from '../testing/example-factories';
import { lowerScreen, press, useScreen, useWideFont } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { RoundResultComponent } from './round-result.component';

/** The rows of the table as a person reads them: `In Zehnern | 7 | 9`. */
function rows(): string[] {
  return page
    .getByRole('row')
    .elements()
    .slice(1)
    .map((row: Element) => [...row.children].map((cell: Element) => cell.textContent.trim()).join(' | '));
}

describe('RoundResultComponent', () => {
  let fixture: ComponentFixture<RoundResultComponent>;

  async function show(result: ResultScreen, contract: ContractScreen | null = createExampleContract()): Promise<void> {
    fixture.componentRef.setInput('result', result);
    fixture.componentRef.setInput('contract', contract);
    await fixture.whenStable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(RoundResultComponent);
    fixture.componentRef.setInput('by', 'Trudi');
    fixture.componentRef.setInput('score', { us: 24, them: 42 });
    fixture.componentRef.setInput('target', 200);
    fixture.componentRef.setInput('isShared', true);
    fixture.componentRef.setInput('isReady', false);
    fixture.componentRef.setInput('waitingFor', []);
    fixture.componentRef.setInput('hasNewRules', false);
    fixture.componentRef.setInput('ruleNews', '');
  });

  it('should call it a lost round when the others have made their bid', async () => {
    await show(createExampleResult({ isMade: true, isRoundWon: false }));

    await expect.element(page.getByRole('heading')).toMatchTextContent('Runde verloren');
    await expect.element(page.getByRole('dialog')).toMatchTextContent('90 von Trudi geschafft');
    await expect.element(page.getByRole('img', { name: '90 Ecke' })).toBeVisible();
  });

  it('should lead from the card points to what is written', async () => {
    const result: ResultScreen = createExampleResult({
      lines: [
        { kind: 'CardPoints', points: { us: 65, them: 92 } },
        { kind: 'InTens', points: { us: 7, them: 9 } },
        { kind: 'Bid', points: { us: 0, them: 9 } },
        { kind: 'Doubled', points: { us: 7, them: 18 } },
      ],
      written: { us: 14, them: 36 },
    });

    await show(result, createExampleContract({ doubled: 'Sidi', doubledBy: 'Me' }));

    expect(rows()).toEqual([
      'Kartenpunkte | 65 | 92',
      'In Zehnern | 7 | 9',
      'Gebot 90 |  | +9',
      'Sidi ×2 | +7 | +18',
      'Geschrieben | 14 | 36',
      'Stand (Ziel 200) | 24 | 42',
    ]);
  });

  it('should call a Barrani by its name', async () => {
    await show(
      createExampleResult({ lines: [{ kind: 'Doubled', points: { us: 0, them: 54 } }] }),
      createExampleContract({ doubled: 'SidiAndBarrani', doubledBy: 'Right' }),
    );

    expect(rows()[0]).toBe('Barrani ×4 |  | +54');
  });

  it('should show the points a failed bid has cost', async () => {
    const result: ResultScreen = createExampleResult({
      isMade: false,
      isRoundWon: true,
      lines: [
        { kind: 'CardPoints', points: { us: 257, them: 0 } },
        { kind: 'Forfeited', points: { us: 0, them: -8 } },
        { kind: 'Bid', points: { us: 9, them: 0 } },
      ],
    });

    await show(result);

    await expect.element(page.getByRole('dialog')).toMatchTextContent('90 von Trudi nicht geschafft');
    expect(rows().slice(0, 3)).toEqual(['Kartenpunkte (Match) | 257 | 0', 'Verfallen |  | −8', 'Gebot 90 | +9 | ']);
  });

  it.each([
    { hasWon: true, title: 'Gewonnen!' },
    { hasWon: false, title: 'Verloren' },
  ])('should say "$title" at the end of a game, with how it stands and only then the last round', async ({ hasWon, title }) => {
    await show(createExampleResult({ hasWon }));

    await expect.element(page.getByRole('heading')).toMatchTextContent(title);
    await expect.element(page.getByRole('dialog')).toMatchTextContent(/Wir\s*24\s*42\s*Gegner\s*Ziel 200 erreicht\s*Die letzte Runde/);
    expect(rows().at(-1)).toBe('Geschrieben | 7 | 18');
  });

  it.each([280, 320])('should have the whole score in sight on a phone of %i pixels', async (width) => {
    useWideFont();
    fixture.componentRef.setInput('score', { us: 1085, them: 2507 });
    await show(createExampleResult({ hasWon: false }));

    await useScreen(width, 568);

    // The title has the room between the margins. A row that reaches into the margin does not scroll yet, but with other letters it would.
    const room: number = page.getByRole('heading').element().clientWidth;
    const parts: Element[] = [...page.getByRole('dialog').element().children];
    expect(parts.filter((part: Element) => part.scrollWidth > room)).toEqual([]);
  });

  it('should only scroll where something in it does not fit, and not for the empty space at the end', async () => {
    await show(createExampleResult({ hasWon: true }));
    await useScreen(1280, 900);

    const { scrolling, cutOff } = await lowerScreen(page.getByRole('dialog').element(), 900, 540);

    expect(scrolling).toEqual(cutOff);
    expect(cutOff).toContain(540);
    expect(cutOff).not.toContain(900);
  });

  it('should have one thing that is wanted most at the end of a game, and say what it does', async () => {
    const wishes: string[] = [];
    const { goOn, leave, toSetup } = fixture.componentInstance;
    goOn.subscribe(() => wishes.push('again'));
    leave.subscribe(() => wishes.push('leave'));
    toSetup.subscribe(() => wishes.push('setup'));
    await show(createExampleResult({ hasWon: true }));

    await press(page.getByRole('button', { name: 'Nochmals spielen Gleicher Tisch, gleiche Regeln' }));
    await press(page.getByRole('button', { name: 'Tisch verlassen Dein Platz wird frei' }));
    await press(page.getByRole('button', { name: 'Regeln und Plätze ändern' }));

    expect(wishes).toEqual(['again', 'leave', 'setup']);
    expect([...document.querySelectorAll('.primary')].length).toBe(1);
    await expect.element(page.getByRole('button', { name: 'Letzter Stich' })).toBeVisible();
  });

  it('should speak neither of seats nor of other rules to somebody who plays alone: the settings have them', async () => {
    fixture.componentRef.setInput('isShared', false);
    await show(createExampleResult({ hasWon: true }));

    await expect.element(page.getByRole('button', { name: 'Zur Startseite', exact: true })).toBeVisible();
    expect(page.getByRole('button', { name: /ändern/ }).elements()).toEqual([]);
  });

  it('should say that the next game has other rules, and above the button who has changed them', async () => {
    fixture.componentRef.setInput('hasNewRules', true);
    fixture.componentRef.setInput('ruleNews', 'Beat hat die Regeln geändert: Offiziell. Bereit?');
    await show(createExampleResult({ hasWon: true }));

    await expect.element(page.getByRole('button', { name: 'Nochmals spielen Gleicher Tisch, neue Regeln' })).toBeVisible();
    await expect.element(page.getByRole('status')).toMatchTextContent('Beat hat die Regeln geändert: Offiziell. Bereit?');
  });

  it('should take the focus, so that it is read out', async () => {
    await show(createExampleResult());

    await expect.element(page.getByRole('dialog', { name: 'Runde verloren' })).toHaveFocus();
  });

  it('should show no table when nobody has bid', async () => {
    await show(createExampleResult({ lines: [], written: { us: 0, them: 0 } }), null);

    await expect.element(page.getByRole('heading')).toMatchTextContent('Niemand hat geboten');
    expect(page.getByRole('table').elements()).toEqual([]);
  });

  it('should go on once and then name whom the table waits for', async () => {
    const wishes: string[] = [];
    fixture.componentInstance.goOn.subscribe(() => wishes.push('go on'));
    await show(createExampleResult());

    await press(page.getByRole('button', { name: 'Weiter' }));
    fixture.componentRef.setInput('isReady', true);
    fixture.componentRef.setInput('waitingFor', ['Beat', 'Carla']);

    await expect.element(page.getByRole('button', { name: 'Warten auf Beat, Carla …' })).toBeDisabled();
    expect(wishes).toEqual(['go on']);
  });

  it('should also name whom another game waits for', async () => {
    fixture.componentRef.setInput('isReady', true);
    fixture.componentRef.setInput('waitingFor', ['Beat']);

    await show(createExampleResult({ hasWon: false }));

    await expect.element(page.getByRole('button', { name: 'Warten auf Beat …' })).toBeDisabled();
  });
});
