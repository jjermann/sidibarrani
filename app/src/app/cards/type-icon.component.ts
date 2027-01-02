import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { GameType } from '../api/types';
import { Suits } from './suits';
import { CardSymbol } from './symbols';

/** A game type as it is shown everywhere: one drawing in its own colours, on paper. */
@Component({
  selector: 'app-type-icon',
  templateUrl: './type-icon.component.html',
  styleUrl: './type-icon.component.scss',
})
export class TypeIconComponent {
  private readonly suits: Suits = inject(Suits);

  public readonly type: InputSignal<GameType> = input.required<GameType>();

  protected readonly symbol: Signal<CardSymbol> = computed(() => this.suits.of(null).symbols[this.type()]);
}
