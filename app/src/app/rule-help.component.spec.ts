import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { RuleSet } from './api/types';
import { RuleHelpComponent } from './rule-help.component';
import { createExampleRules } from './testing/example-factories';
import { press } from './testing/page';

describe('RuleHelpComponent', () => {
  let fixture: ComponentFixture<RuleHelpComponent>;

  async function show(rules: RuleSet | null): Promise<string> {
    fixture.componentRef.setInput('rules', rules);
    await fixture.whenStable();
    await press(page.getByText('So geht es'));

    return (fixture.nativeElement as HTMLElement).innerText;
  }

  beforeEach(() => {
    fixture = TestBed.createComponent(RuleHelpComponent);
  });

  it('should explain the house rules where there is no table yet', async () => {
    const text: string = await show(null);

    expect(text).toContain('Obenabe');
    expect(text).toContain('Die Runde zählt doppelt');
    expect(text).toContain('Barrani ×4');
  });

  it('should only explain what counts at this table', async () => {
    const text: string = await show(createExampleRules({ doubling: 'Sidi', multiplies: 'BidOnly', noTrumpGames: false }));

    expect(text).toContain('Das Gebot zählt doppelt');
    expect(text).not.toContain('Barrani');
    expect(text).not.toContain('Obenabe');
  });

  it('should say nothing about a Sidi where there is none', async () => {
    expect(await show(createExampleRules({ doubling: 'None' }))).not.toContain('Sidi');
  });
});
