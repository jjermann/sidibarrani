import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Locator, page } from 'vitest/browser';
import { TableScreen } from '../api/types';
import { Decks } from '../cards/decks';
import { createExampleBids, createExampleContract, createExampleTable } from '../testing/example-factories';
import { press } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { BiddingPanelComponent } from './bidding-panel.component';

const MAY_DOUBLE: Partial<TableScreen> = { sidi: 38, contract: createExampleContract(), moment: 1 };
const LEAVE_IT: RegExp = /^(Passen|Nichts sagen)$/;

describe('BiddingPanelComponent', () => {
  let fixture: ComponentFixture<BiddingPanelComponent>;
  let answers: number[];

  async function show(table: TableScreen): Promise<void> {
    fixture.componentRef.setInput('table', table);
    await fixture.whenStable();
  }

  function button(name: string | RegExp): Locator {
    return page.getByRole('button', { name });
  }

  beforeEach(() => {
    answers = [];
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(BiddingPanelComponent);
    fixture.componentRef.setInput('hasDoubling', true);
    fixture.componentInstance.answered.subscribe((answer: number) => answers.push(answer));
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('should bid the chosen points and game type', async () => {
    await show(createExampleTable({ bids: createExampleBids([40, 50]) }));

    await press(button('Ecke'));
    await press(button('Höher bieten'));
    await press(button('50 Ecke bieten'));

    expect(answers).toEqual([502]);
  });

  it('should bid the same in the words of the chosen deck, also when it changes in between', async () => {
    await show(createExampleTable({ bids: createExampleBids([40, 50]) }));
    await press(button('Ecke'));

    TestBed.inject(Decks).chosen.set('swiss-hasle');
    await expect.element(button('Schellen')).toHaveAttribute('aria-pressed', 'true');
    await press(button('40 Schellen bieten'));

    expect(answers).toEqual([402]);
    expect(button('Obenabe').elements().length).toBe(1);
  });

  it('should start again at the lowest bid when somebody has bid higher', async () => {
    await show(createExampleTable({ bids: createExampleBids([40, 50, 60, 70]) }));
    await press(button('Höher bieten'));

    await show(createExampleTable({ bids: createExampleBids([60, 70]) }));

    await expect.element(button('60 Schaufel bieten')).toBeEnabled();
  });

  it('should keep prepared points that can still be bid when somebody bids less', async () => {
    await show(createExampleTable({ isMyTurn: false, pass: null, bids: createExampleBids([40, 50, 60, 70, 80]) }));
    await press(button('Höher bieten'));
    await press(button('Höher bieten'));
    await press(button('Höher bieten'));

    await show(createExampleTable({ bids: createExampleBids([60, 70, 80]) }));

    await expect.element(button('70 Schaufel bieten')).toBeEnabled();
  });

  it('should keep the chosen game type when the same view comes again or somebody bids', async () => {
    await show(createExampleTable({ bids: createExampleBids([40, 50, 60]) }));
    await press(button('Herz'));

    await show(createExampleTable({ bids: createExampleBids([40, 50, 60]) }));
    await show(createExampleTable({ bids: createExampleBids([60]) }));

    await expect.element(button('60 Herz bieten')).toBeEnabled();
  });

  it('should let a bid be prepared while others think, but not said', async () => {
    await show(createExampleTable({ isMyTurn: false, pass: null }));

    await press(button('Herz'));

    await expect.element(button('40 Herz bieten')).toBeDisabled();
    await expect.element(button('Passen')).toBeDisabled();
  });

  it('should call a Sidi only with the second tap', async () => {
    await show(createExampleTable(MAY_DOUBLE));

    await press(button('Sidi sagen'));
    const afterOneTap: number[] = [...answers];
    await press(button('Nochmals tippen'));

    expect(afterOneTap).toEqual([]);
    expect(answers).toEqual([38]);
  });

  it('should remember the first tap while others only pass', async () => {
    await show(createExampleTable(MAY_DOUBLE));
    await press(button('Sidi sagen'));

    await show(createExampleTable({ ...MAY_DOUBLE, sidi: null }));
    await show(createExampleTable(MAY_DOUBLE));
    await press(button('Nochmals tippen'));

    expect(answers).toEqual([38]);
  });

  it('should forget the first tap when it would double another bid', async () => {
    await show(createExampleTable(MAY_DOUBLE));
    await press(button('Sidi sagen'));

    await show(createExampleTable({ ...MAY_DOUBLE, contract: createExampleContract({ by: 'Left' }), moment: 2 }));

    await expect.element(button('Sidi sagen')).toBeEnabled();
    expect(answers).toEqual([]);
  });

  it('should offer a Barrani in the place of the Sidi', async () => {
    await show(createExampleTable({ question: 'BarraniOrNothing', pass: null, nothing: 37, barrani: 39, bids: null }));

    await press(button('Nichts sagen'));

    await expect.element(button('Barrani sagen')).toBeEnabled();
    expect(answers).toEqual([37]);
  });

  it('should keep every button in its place whatever is asked', async () => {
    const questions: TableScreen[] = [
      createExampleTable(),
      createExampleTable(MAY_DOUBLE),
      createExampleTable({ ...MAY_DOUBLE, question: 'SidiOrNothing', pass: null, nothing: 37 }),
      createExampleTable({ question: 'BarraniOrNothing', pass: null, nothing: 37, barrani: 39, bids: null }),
      createExampleTable({ isMyTurn: false, pass: null }),
    ];
    const places: string[] = [];

    for (const question of questions) {
      await show(question);
      places.push(
        [button(LEAVE_IT), button(/bieten$/).last(), button(/^(Sidi|Barrani) sagen$/)]
          .map((found: Locator) => JSON.stringify(found.element().getBoundingClientRect()))
          .join(),
      );
    }

    expect(new Set(places).size).toBe(1);
  });

  it('should not offer a Sidi when the rules know none', async () => {
    fixture.componentRef.setInput('hasDoubling', false);

    await show(createExampleTable());

    await expect.element(button('Passen')).toBeEnabled();
    expect(button(/Sidi/).elements()).toEqual([]);
  });
});
