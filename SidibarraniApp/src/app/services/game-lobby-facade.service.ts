import { Injectable } from '@angular/core';
import { lastValueFrom, Observable } from 'rxjs';
import { GameLobby, GameLobbyClient, ValidationResult } from '../openapi/openapi';

@Injectable({
  providedIn: 'root'
})
export class GameLobbyFacadeService {

  constructor(
    public gameLobbyClient: GameLobbyClient
  ) { }


  public getGameLobbyList(): Promise<GameLobby[]> {
    return lastValueFrom(this.gameLobbyClient.getGameLobbyList());
  }

  public getGameLobby(gameId: string): Promise<GameLobby> {
    return lastValueFrom(this.gameLobbyClient.getGameLobby(gameId));
  }

  public joinGameLobby(gameId: string, playerId: string): Observable<ValidationResult> {
    return this.gameLobbyClient.joinGameLobby(gameId, playerId);
  }

  public createGameLobby(gameName: string): Observable<string> {
    return this.gameLobbyClient.createGameLobby(gameName);
  }

  public proceed(gameId: string, playerId: string) {
    return lastValueFrom(this.gameLobbyClient.proceed(gameId, playerId));
  }
}
