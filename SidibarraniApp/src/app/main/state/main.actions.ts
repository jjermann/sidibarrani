import { createAction, props } from "@ngrx/store";

export const joinRequested = createAction(
  '[Main page] Join game lobby requested',
  props<{
    gameId: string,
    playerId: string
  }>()
);
export const createRequested = createAction(
  '[Main page] Create game lobby requested',
  props<{
    gameName: string
  }>()
);
export const joinSuccess = createAction(
  '[Main page] Join game lobby Success'
);
export const createSuccess = createAction(
  '[Main page] Create game lobby Success',
  props<{
    gameId: string
  }>()
);
export const error = createAction(
  '[Main page] Error',
  props<{
    message: string
  }>()
);
export const updated = createAction(
  '[Main page] Updated'
);
