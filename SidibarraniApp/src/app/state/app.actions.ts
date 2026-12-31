import { createAction, props } from "@ngrx/store";

export const loginRequested = createAction(
  '[App] Login requested',
  props<{
    playerName: string
  }>()
);
