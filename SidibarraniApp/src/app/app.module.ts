import { HttpClientModule } from '@angular/common/http';
import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';

import { environment } from 'src/environments/environment';
import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { API_BASE_URL } from './openapi/openapi';
import { SidibarraniMainComponent } from './sidibarrani-main/sidibarrani-main.component';
import { WeatherComponent } from './weather/weather.component';

@NgModule({
  declarations: [
    AppComponent,
    SidibarraniMainComponent,
    WeatherComponent
  ],
  imports: [
    BrowserModule,
    AppRoutingModule,
    HttpClientModule
  ],
  providers: [
    {
      provide: API_BASE_URL,
      useValue: environment.API_BASE_URL
    },
  ],
  bootstrap: [AppComponent]
})
export class AppModule { }
