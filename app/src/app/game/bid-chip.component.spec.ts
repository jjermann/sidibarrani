import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { Bid } from '../api/types';
import { createExampleBid } from '../testing/example-factories';
import { createRoomApiStub } from '../testing/room-api.stub';
import { BidChipComponent } from './bid-chip.component';

describe('BidChipComponent', () => {
  let fixture: ComponentFixture<BidChipComponent>;

  async function show(isMade: boolean | null, bid: Bid = createExampleBid()): Promise<void> {
    fixture.componentRef.setInput('bid', bid);
    fixture.componentRef.setInput('isMade', isMade);
    await fixture.whenStable();
  }

  function check(): Element | null {
    return document.querySelector('.chip__check');
  }

  /** The line through the number. */
  function line(): CSSStyleDeclaration {
    return getComputedStyle(page.getByText('90', { exact: true }).element(), '::after');
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(BidChipComponent);
  });

  it('should have no mark as long as both can happen', async () => {
    await show(null);

    await expect.element(page.getByRole('img', { name: '90 Ecke', exact: true })).toMatchTextContent('90');
    expect([check(), line().content]).toEqual([null, 'none']);
  });

  it('should end with a check once the bid is made, and say so', async () => {
    await show(true);

    const chip: Element = page.getByRole('img', { name: '90 Ecke, geschafft', exact: true }).element();
    expect(chip.lastElementChild).toBe(check());
    expect(line().content).toBe('none');
  });

  it('should cross out the number once the bid cannot be made any more, but not the suit, and say so', async () => {
    await show(false);

    await expect.element(page.getByRole('img', { name: '90 Ecke, nicht mehr zu schaffen', exact: true })).toBeVisible();
    const number: DOMRect = page.getByText('90', { exact: true }).element().getBoundingClientRect();
    const suit: DOMRect = document.querySelector('app-type-icon')!.getBoundingClientRect();
    const beyond: number = -Number.parseFloat(line().right);
    expect(check()).toBeNull();
    expect(Number.parseFloat(line().width)).toBeGreaterThan(number.width);
    expect(number.right + beyond).toBeLessThan(suit.left);
  });
});
