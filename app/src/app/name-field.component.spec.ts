import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { NameFieldComponent } from './name-field.component';
import { Me } from './shared/me';

describe('NameFieldComponent', () => {
  let me: Me;

  async function open(): Promise<ComponentFixture<NameFieldComponent>> {
    const fixture: ComponentFixture<NameFieldComponent> = TestBed.createComponent(NameFieldComponent);
    await fixture.whenStable();

    return fixture;
  }

  beforeEach(() => {
    me = TestBed.inject(Me);
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('should ask for the name when somebody needed it and there was none', async () => {
    await open();
    const before: Element[] = page.getByRole('alert').elements();

    me.nameOrAsk();

    await expect.element(page.getByRole('alert')).toMatchTextContent('Wie heisst du?');
    await expect.element(page.getByLabelText('Dein Name')).toHaveFocus();
    expect(before).toEqual([]);
  });

  it('should not go on asking on the next page', async () => {
    const first: ComponentFixture<NameFieldComponent> = await open();
    me.nameOrAsk();
    await expect.element(page.getByRole('alert')).toBeVisible();

    first.destroy();
    await open();

    await expect.element(page.getByLabelText('Dein Name')).toBeVisible();
    await expect.element(page.getByLabelText('Dein Name')).not.toHaveFocus();
    expect(page.getByRole('alert').elements()).toEqual([]);
  });
});
