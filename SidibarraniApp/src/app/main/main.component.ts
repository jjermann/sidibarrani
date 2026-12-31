import { Component, OnDestroy, OnInit } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Store } from '@ngrx/store';
import { GameLobby, Player } from '../openapi/openapi';
import { GameLobbyFacadeService } from '../services/game-lobby-facade.service';
import { IdentityFacadeService } from '../services/identity-facade.service';
import { MainState } from './state/main.reducers';
import * as MainActions from './state/main.actions';

@Component({
  selector: 'app-main',
  templateUrl: './main.component.html',
  styleUrls: ['./main.component.scss']
})
export class MainComponent implements OnInit, OnDestroy {
  private intervalId: NodeJS.Timer | null = null;

  public gameLobbyList: GameLobby[] = [];
  public formGroup = new FormGroup({
    gameName: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.minLength(5),
        Validators.maxLength(20)
       ]
    })
  });

  constructor(
    public store: Store<MainState>,
    public gameLobbyFacadeService: GameLobbyFacadeService,
    public identityFacadeService: IdentityFacadeService,
    public router: Router
  ) { }

  public get player(): Player {
    return this.identityFacadeService.player;
  }

  public async ngOnInit(): Promise<void> {
    this.intervalId = setInterval(async () => this.gameLobbyList = await this.gameLobbyFacadeService.getGameLobbyList(), 100);
  }

  public ngOnDestroy(): void {
    if (!!this.intervalId) {
      clearInterval(this.intervalId);
    }
  }

  public create(): void {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    const gameName = this.formGroup.controls.gameName.value;
    this.store.dispatch(MainActions.createRequested({ gameName }));
  }

  public joinGame(gameId: string): void {
    this.store.dispatch(MainActions.joinRequested(
      {
        gameId,
        playerId: this.player.id!
      })
    );
  }
}
