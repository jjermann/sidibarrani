import { createReducer, on } from "@ngrx/store";
import * as MainActions from "./main.actions";
import * as AppState from "../../state/app.reducers";

export interface MainState {
  currentGameId: string | undefined,
};

export interface State extends AppState.State {
  mainState: MainState
};

export const initialState: MainState = {
  currentGameId: undefined
};

export const mainReducer = createReducer<MainState>(
  initialState,
  on(MainActions.createRequested, state => {
    return {
      ...state
    };
  }),
  on(MainActions.joinRequested, state => {
    return {
      ...state
    };
  }),

  on(MainActions.createSuccess, (state, action) => {
    return {
      ...state,
      currentGameId: action.gameId
    };
  }),
  on(MainActions.joinSuccess, (state, action) => {
    return {
      ...state,
      currentGameId: action.gameId
    };
  }),
  on(MainActions.updated, state => {
    return {
      ...state
    }
  })
);
