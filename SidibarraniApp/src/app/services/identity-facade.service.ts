import { Injectable, OnInit } from '@angular/core';
import { CookieService } from 'ngx-cookie-service';
import { lastValueFrom } from 'rxjs';
import { IdentityClient, Player } from '../openapi/openapi';

@Injectable({
  providedIn: 'root'
})
export class IdentityFacadeService implements OnInit {
  private readonly cookieName = 'SidiBarraniPlayerId';
  private playerInternal: Player | null = null;

  constructor(
    public identityClient: IdentityClient,
    public cookieService: CookieService
  ) { }

  public get loggedIn(): boolean {
    return !!this.playerInternal;
  }

  public get player(): Player {
    if (!this.playerInternal) {
      throw new Error('Not logged in yet.');
    }

    return this.playerInternal;
  }

  public ngOnInit() {
    this.playerInternal = this.getPlayerFromCookie();
  }

  public async login(playerName: string): Promise<void> {
    if (this.loggedIn) {
      throw new Error('Already logged in.');
    }

    const playerId = await (await lastValueFrom(this.identityClient.login(playerName))).id!;
    this.cookieService.set(this.cookieName, playerId);
    this.playerInternal = this.getPlayerFromCookie();
  }

  private getPlayerFromCookie(): Player {
    const playerId = this.cookieService.get(this.cookieName);
    return new Player({
      id: playerId,
      name: playerId
    });
  }
}
