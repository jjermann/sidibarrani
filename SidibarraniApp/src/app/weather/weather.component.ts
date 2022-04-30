import { Component } from '@angular/core';
import { lastValueFrom } from 'rxjs';
import { WeatherForecast, WeatherForecastClient } from '../openapi/openapi';

@Component({
  selector: 'app-weather',
  templateUrl: './weather.component.html',
  styleUrls: ['./weather.component.scss']
})
export class WeatherComponent {
  public weatherForecastList: WeatherForecast[] = [];

  constructor(public weatherForecastClient: WeatherForecastClient) {
  }

  public async ngOnInit(): Promise<void> {
      this.weatherForecastList = await lastValueFrom(this.weatherForecastClient.getWeatherForecast());
  }
}
