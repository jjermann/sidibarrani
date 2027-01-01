import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Locator, page, userEvent } from 'vitest/browser';
import { RulesChange, RuleSet } from '../api/types';
import { Me } from '../shared/me';
import { createExampleRules } from '../testing/example-factories';
import { press } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { RuleEditorComponent } from './rule-editor.component';

describe('RuleEditorComponent', () => {
  let fixture: ComponentFixture<RuleEditorComponent>;
  let changes: RuleSet[];

  beforeEach(async () => {
    changes = [];
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(RuleEditorComponent);
    fixture.componentRef.setInput('rules', createExampleRules());
    fixture.componentRef.setInput('preset', 'House');
    fixture.componentRef.setInput('isEditable', true);
    fixture.componentInstance.changed.subscribe(({ after }: RulesChange) => changes.push(after));
    await fixture.whenStable();
  });

  afterEach(() => {
    localStorage.clear();
  });

  async function openSettings(): Promise<void> {
    await press(page.getByRole('button', { name: 'Regeln anpassen' }));
  }

  it('should take a whole preset with one touch', async () => {
    await press(page.getByRole('button', { name: 'Offiziell' }));

    expect(changes).toEqual([createExampleRules({ counting: 'Points', multiplies: 'BidOnly' })]);
  });

  it.each([
    { preset: 'House', rules: {}, pressed: ['true', 'false', 'false'], words: 'Gezählt wird in Zehnern, mit Sidi und Barrani.' },
    { preset: 'Published', rules: {}, pressed: ['false', 'true', 'false'], words: 'Genaue Punkte, mit Sidi, aber ohne Barrani.' },
    {
      preset: 'Custom',
      rules: { target: 500, noTrumpGames: false },
      pressed: ['false', 'false', 'true'],
      words: 'Hausregeln, aber Obenabe und Undenufe: nein, Zielpunkte: 500 (geschrieben 50).',
    },
    {
      preset: 'Custom',
      rules: { target: 500, counting: 'Points', multiplies: 'BidOnly' },
      pressed: ['false', 'false', 'true'],
      words: 'Offiziell, aber Zielpunkte: 500.',
    },
  ] as const)('should say in a few words what $preset means: "$words"', async ({ preset, rules, pressed, words }) => {
    fixture.componentRef.setInput('preset', preset);
    fixture.componentRef.setInput('rules', createExampleRules(rules));

    await expect.element(page.getByText(words)).toBeVisible();
    expect(
      page
        .getByRole('group', { name: 'Regeln' })
        .getByRole('button')
        .elements()
        .map((button: Element) => button.getAttribute('aria-pressed')),
    ).toEqual(pressed);
  });

  it('should lead back to the own rules after a look at others', async () => {
    const own: RuleSet = createExampleRules({ target: 500 });
    TestBed.inject(Me).rules.set({ preset: 'House', rules: own });

    await press(page.getByRole('button', { name: 'Eigene' }));

    expect(changes).toEqual([own]);
    await expect.element(page.getByText('Schritte beim Bieten')).not.toBeVisible();
  });

  it('should open the settings for somebody who has no own rules yet', async () => {
    await press(page.getByRole('button', { name: 'Eigene' }));

    await expect.element(page.getByText('Schritte beim Bieten')).toBeVisible();
    expect(changes).toEqual([]);
  });

  it('should lead back from the settings, and open them again with the same button', async () => {
    await press(page.getByRole('button', { name: 'Eigene' }));
    await expect.element(page.getByText('Schritte beim Bieten')).toBeVisible();

    await press(page.getByRole('button', { name: 'Zurück' }));
    await expect.element(page.getByText('Schritte beim Bieten')).not.toBeVisible();
    await press(page.getByRole('button', { name: 'Eigene' }));

    await expect.element(page.getByText('Schritte beim Bieten')).toBeVisible();
  });

  it('should send a number as a number and a choice by its name', async () => {
    await openSettings();

    await userEvent.selectOptions(page.getByRole('combobox', { name: 'Schritte beim Bieten' }), '5');
    await userEvent.selectOptions(page.getByRole('combobox', { name: 'Schreiben' }), 'genaue Punkte');

    expect(changes).toEqual([createExampleRules({ bidStep: 5 }), createExampleRules({ counting: 'Points' })]);
  });

  it('should know the values of a preset by itself, and say what a change begins with', async () => {
    const whole: RulesChange[] = [];
    fixture.componentInstance.changed.subscribe((change: RulesChange) => whole.push(change));
    fixture.componentRef.setInput('rules', null);
    fixture.componentRef.setInput('preset', 'Published');
    await openSettings();
    const shown: Locator = page.getByRole('combobox', { name: 'Schreiben' });
    await expect.element(shown).toHaveDisplayValue('genaue Punkte');

    await userEvent.selectOptions(shown, 'in Zehnern, gerundet');

    const before: RuleSet = createExampleRules({ counting: 'Points', multiplies: 'BidOnly' });
    expect(whole).toEqual([{ before, after: { ...before, counting: 'Tens' } }]);
  });

  it('should show what is in force until the server agrees', async () => {
    const step: Locator = page.getByRole('combobox', { name: 'Schritte beim Bieten' });
    const noTrump: Locator = page.getByRole('switch', { name: 'Obenabe und Undenufe' });
    await openSettings();

    await userEvent.selectOptions(step, '5');
    await press(noTrump);

    expect(changes.length).toBe(2);
    await expect.element(step).toHaveValue('10');
    await expect.element(noTrump).toBeChecked();
  });

  it('should only name the rules to somebody who cannot change them', async () => {
    fixture.componentRef.setInput('isEditable', false);

    await expect.element(page.getByText('Hausregeln')).toBeVisible();
    await press(page.getByRole('button', { name: 'Alle Regeln ansehen' }));

    const rules: Locator = page.getByRole('dialog', { name: 'Alle Regeln ansehen' });
    await expect.element(rules).toMatchTextContent(/Bieten\s*Schritte beim Bieten\s*10\s*Obenabe und Undenufe\s*ja/);
    await expect.element(rules).toMatchTextContent(/Zählen\s*Schreiben\s*in Zehnern, gerundet/);
    expect(page.getByRole('combobox').elements()).toEqual([]);
  });
});
