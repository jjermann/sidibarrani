import { Injectable } from '@angular/core';
import { CanActivate, Router } from '@angular/router';
import { IdentityFacadeService } from './identity-facade.service';

@Injectable({
  providedIn: 'root'
})
export class AuthGuard implements CanActivate {
  constructor(
    public identityFacadeService: IdentityFacadeService,
    public router: Router
  ) { }

  async canActivate(): Promise<boolean> {
    console.log('canActivate');

    const isLoggedIn = this.identityFacadeService.loggedIn;
    if (!isLoggedIn) {
      console.log('should route');
      await this.router.navigate(['/login'], { queryParams: {}});
    }

    return isLoggedIn;
  }
}
