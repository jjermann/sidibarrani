import { Component } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Store } from '@ngrx/store';
import { IdentityFacadeService } from '../services/identity-facade.service';
import { State } from '../state/app.reducers';
import * as Actions from '../state/app.actions';

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.scss']
})
export class LoginComponent {
  constructor(
    public store: Store<State>,
    public identityFacadeService: IdentityFacadeService,
    public router: Router
  ) { }

  public formGroup = new FormGroup({
    playerName: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.minLength(5),
        Validators.maxLength(20)
       ]
    })
  });

  public login(): void {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    const playerName = this.formGroup.controls.playerName.value;
    this.store.dispatch(Actions.loginRequested({ playerName }));
  }
}
