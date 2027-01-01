import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Locator, page, userEvent } from 'vitest/browser';
import { RuleSet } from '../api/types';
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
    fixture.componentInstance.changed.subscribe((rules: RuleSet) => changes.push(rules));
    await fixture.whenStable();
  });

  async function openSettings(): Promise<void> {
    await press(page.getByText('Regeln anpassen'));
  }

  it('should take a whole preset with one touch', async () => {
    await press(page.getByRole('button', { name: 'Offiziell' }));

    expect(changes).toEqual([createExampleRules({ counting: 'Points', multiplies: 'BidOnly' })]);
  });

  it.each([
    { preset: 'House', pressed: ['true', 'false'], words: 'Gezählt wird in Zehnern, mit Sidi und Barrani.' },
    { preset: 'Published', pressed: ['false', 'true'], words: 'Genaue Punkte, mit Sidi, aber ohne Barrani.' },
    { preset: 'Custom', pressed: ['false', 'false'], words: 'Angepasst, siehe unten.' },
  ] as const)('should say in a few words what $preset means', async ({ preset, pressed, words }) => {
    fixture.componentRef.setInput('preset', preset);

    await expect.element(page.getByText(words)).toBeVisible();
    expect(
      page
        .getByRole('group', { name: 'Regeln' })
        .getByRole('button')
        .elements()
        .map((button: Element) => button.getAttribute('aria-pressed')),
    ).toEqual(pressed);
  });

  it('should send a number as a number and a choice by its name', async () => {
    await openSettings();

    await userEvent.selectOptions(page.getByRole('combobox', { name: 'Schritte beim Bieten' }), '5');
    await userEvent.selectOptions(page.getByRole('combobox', { name: 'Schreiben' }), 'genaue Punkte');

    expect(changes).toEqual([createExampleRules({ bidStep: 5 }), createExampleRules({ counting: 'Points' })]);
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

    await press(page.getByText('Alle Regeln ansehen'));

    await expect.element(page.getByRole('heading', { name: 'Regeln: Hausregeln' })).toBeVisible();
    await expect
      .element(page.getByRole('group', { name: 'Bieten' }))
      .toMatchTextContent(/Schritte beim Bieten\s*10\s*Obenabe und Undenufe\s*ja/);
    await expect.element(page.getByRole('group', { name: 'Zählen' })).toMatchTextContent(/Schreiben\s*in Zehnern, gerundet/);
    expect(page.getByRole('combobox').elements()).toEqual([]);
  });
});
