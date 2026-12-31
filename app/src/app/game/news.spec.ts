import { RoomScreen, TableScreen } from '../api/types';
import {
  createExampleContract,
  createExamplePlay,
  createExampleRoom,
  createExampleRoomWith,
  createExampleTable,
  createExampleTrick,
} from '../testing/example-factories';
import { announcementOf, soundsOf } from './news';

const OTHERS_TURN: Partial<TableScreen> = { isMyTurn: false };

function roomWith(table: TableScreen): RoomScreen {
  return createExampleRoom({ table });
}

describe('announcementOf', () => {
  it('should name whoever has just called a Sidi', () => {
    const before: TableScreen = createExampleTable({ contract: createExampleContract() });
    const after: TableScreen = createExampleTable({ contract: createExampleContract({ doubled: 'Sidi', doubledBy: 'Left' }) });

    expect(announcementOf(before, after)).toEqual({ by: 'Left', call: 'Sidi' });
  });

  it('should announce a Barrani on top of a Sidi', () => {
    const before: TableScreen = createExampleTable({ contract: createExampleContract({ doubled: 'Sidi', doubledBy: 'Left' }) });
    const after: TableScreen = createExamplePlay({ contract: createExampleContract({ doubled: 'SidiAndBarrani', doubledBy: 'Right' }) });

    expect(announcementOf(before, after)).toEqual({ by: 'Right', call: 'SidiAndBarrani' });
  });

  it('should say what is played when the bidding is over', () => {
    const before: TableScreen = createExampleTable({ contract: createExampleContract() });

    expect(announcementOf(before, createExamplePlay())).toEqual({ by: 'Right', call: null });
  });

  it('should stay silent when a called Sidi is only still there', () => {
    const doubled: TableScreen = createExamplePlay({ contract: createExampleContract({ doubled: 'Sidi', doubledBy: 'Left' }) });

    expect(announcementOf(doubled, { ...doubled, moment: 2 })).toBeNull();
  });
});

describe('soundsOf', () => {
  it('should sound a card and then the own turn', () => {
    const before: RoomScreen = roomWith(createExamplePlay(OTHERS_TURN));
    const after: RoomScreen = roomWith(createExamplePlay({ trick: createExampleTrick().slice(1, 2) }));

    expect(soundsOf(before, after)).toEqual(['card', 'turn']);
  });

  it('should sound a cleared table', () => {
    const before: RoomScreen = roomWith(createExamplePlay({ trick: createExampleTrick(), isTrickFull: true }));

    expect(soundsOf(before, roomWith(createExamplePlay()))).toEqual(['clear']);
  });

  it('should sound a call, also when the same is said again', () => {
    const table: TableScreen = createExampleTable(OTHERS_TURN);
    const before: RoomScreen = createExampleRoomWith('Left', { lastCall: { number: 1, kind: 'Pass' } }, { table });
    const after: RoomScreen = createExampleRoomWith('Left', { lastCall: { number: 5, kind: 'Pass' } }, { table });

    expect(soundsOf(before, after)).toEqual(['call']);
  });

  it('should sound a Sidi differently from any other call', () => {
    const contract = createExampleContract();
    const before: RoomScreen = roomWith(createExampleTable({ ...OTHERS_TURN, contract }));
    const after: RoomScreen = createExampleRoomWith(
      'Left',
      { lastCall: { number: 3, kind: 'Sidi' } },
      { table: createExampleTable({ ...OTHERS_TURN, contract: { ...contract, doubled: 'Sidi', doubledBy: 'Left' } }) },
    );

    expect(soundsOf(before, after)).toEqual(['double']);
  });

  it('should stay silent when nothing has happened', () => {
    const room: RoomScreen = roomWith(createExamplePlay({ trick: createExampleTrick().slice(0, 2) }));

    expect(soundsOf(room, structuredClone(room))).toEqual([]);
  });
});
