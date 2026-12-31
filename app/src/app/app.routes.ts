import { Routes } from '@angular/router';
import { LobbyPage } from './lobby/lobby.page';
import { RoomPage } from './room/room.page';
import { TEXTS } from './texts/texts';

export const ROUTES: Routes = [
  { path: '', component: LobbyPage, title: TEXTS.common.appName },
  { path: 'tisch/:code', component: RoomPage, title: TEXTS.common.appName },
  { path: '**', redirectTo: '' },
];
