import { Component } from '@angular/core';
import { Store } from '@ngrx/store';
import { GameLobbyState } from './state/game-lobby.reducer';

@Component({
  selector: 'app-game-lobby',
  templateUrl: './game-lobby.component.html',
  styleUrls: ['./game-lobby.component.scss']
})
export class GameLobbyComponent {
  constructor(public store: Store<GameLobbyState>) {}
}
