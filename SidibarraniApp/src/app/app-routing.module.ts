import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SidibarraniMainComponent } from './sidibarrani-main/sidibarrani-main.component';
import { WeatherComponent } from './weather/weather.component';

const routes: Routes = [
  {
    path: 'main',
    component: SidibarraniMainComponent,
    title: 'Sidiebarrani'
  },
  {
    path: 'weather',
    component: WeatherComponent,
    title: 'Weather'
  },
  {
    path: '',
    redirectTo: '/main',
    pathMatch: 'full'
  },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
