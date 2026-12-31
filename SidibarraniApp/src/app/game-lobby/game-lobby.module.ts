import { NgModule } from '@angular/core';
import { StoreModule } from '@ngrx/store'
import { SharedModule } from '../shared/shared.module';
import { GameLobbyComponent } from './game-lobby.component';
import { gameLobbyReducer } from './state/game-lobby.reducer';

@NgModule({
  declarations: [
    GameLobbyComponent,
  ],
  imports: [
    SharedModule,
    StoreModule.forFeature('game-lobby', gameLobbyReducer)
  ],
})
export class GameLobbyModule { }
