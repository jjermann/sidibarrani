import { Routes } from '@angular/router';
import { RoomPage } from './room/room.page';
import { SettingsPage } from './start/settings.page';
import { StartPage } from './start/start.page';
import { TEXTS } from './texts/texts';

export const ROUTES: Routes = [
  { path: '', component: StartPage, title: TEXTS.common.appName },
  { path: 'einstellungen', component: SettingsPage, title: TEXTS.common.appName },
  { path: 'tisch/:code', component: RoomPage, title: TEXTS.common.appName },
  { path: '**', redirectTo: '' },
];
