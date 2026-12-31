import { HttpClientModule } from '@angular/common/http';
import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { StoreModule } from '@ngrx/store'
import { CookieService } from 'ngx-cookie-service';

import { environment } from 'src/environments/environment';
import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { API_BASE_URL } from './openapi/openapi';
import { LoginComponent } from './login/login.component';
import { SharedModule } from './shared/shared.module';
import { MainModule } from './main/main.module';
import { GameLobbyModule } from './game-lobby/game-lobby.module';
import { appReducer } from './state/app.reducers';
import { EffectsModule } from '@ngrx/effects';

@NgModule({
  declarations: [
    AppComponent,
    LoginComponent,
  ],
  imports: [
    BrowserModule,
    AppRoutingModule,
    HttpClientModule,
    SharedModule,
    MainModule,
    GameLobbyModule,
    StoreModule.forRoot(appReducer, {}),
    EffectsModule.forRoot([])
  ],
  providers: [
    {
      provide: API_BASE_URL,
      useValue: environment.API_BASE_URL
    },
    CookieService
  ],
  bootstrap: [AppComponent]
})
export class AppModule { }
