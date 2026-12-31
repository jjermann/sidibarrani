import { createReducer, on } from "@ngrx/store";
import * as Actions from "./app.actions";

export interface State {
};

export const initialState: State = {
};

export const appReducer = createReducer<State>(
  initialState,
  on(Actions.loginRequested, state => {
    return {
      ...state
    };
  })
);
