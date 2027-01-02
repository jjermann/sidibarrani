import { inject } from '@angular/core';
import { RoomApi } from './api/room-api';
import { RoomScreen } from './api/types';
import { Me } from './shared/me';
import { TEXTS } from './texts/texts';

/** Gives the seat at a table back, for good: in the middle of a game only when that is meant. Says whether it is done. */
export function leavingTables(): (table: RoomScreen) => Promise<boolean> {
  const api: RoomApi = inject(RoomApi);
  const me: Me = inject(Me);

  return async ({ code, isPlaying, isShared, isLastPerson }: RoomScreen): Promise<boolean> => {
    const question: string = isLastPerson ? TEXTS.table.endQuestion : TEXTS.table.leaveQuestion;
    const isLeft: boolean = (!isPlaying || confirm(question)) && (await api.leave(code));

    if (isLeft) {
      me.tableOf(isShared).set('');
    }

    return isLeft;
  };
}
