import { createReducer, on } from "@ngrx/store";
import * as GameLobbyActions from "./game-lobby.actions";
import * as AppState from "../../state/app.reducers";

export interface GameLobbyState {
};

export interface State extends AppState.State {
  gameLobbyState: GameLobbyState
};

export const initialState: GameLobbyState = {};

export const gameLobbyReducer = createReducer<GameLobbyState>(
  initialState,
  on(GameLobbyActions.foo, state => {
    return {
      ...state
    };
  })
);
