import { NgModule } from '@angular/core';
import { StoreModule } from '@ngrx/store'
import { SharedModule } from '../shared/shared.module';
import { MainComponent } from './main.component';
import { mainReducer } from './state/main.reducers';

@NgModule({
  declarations: [
    MainComponent
  ],
  imports: [
    SharedModule,
    StoreModule.forFeature('main', mainReducer)
  ],
})
export class MainModule { }
