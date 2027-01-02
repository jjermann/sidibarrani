import { defineConfig } from 'orval';

// Only the types of what server and app send each other, from the description that the server writes at every build. The requests themselves
// are made in `RoomApi`: they go over the network in one half of the app and into the page in the other.
export default defineConfig({
  api: {
    input: 'openapi.json',
    output: { schemas: 'src/app/api/types', clean: true, override: { enumGenerationType: 'union' } },
  },
});
