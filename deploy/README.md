# Putting it online

One small Linux server, a name that leads to it, and two containers, both described in `compose.yaml`:

```
browser ──HTTPS──► web: Caddy ──HTTP──► server: our image
                   the only one that      API, tables and AIs, and the files of the app:
                   can be reached         `/` the online half, `/app/` the offline one
```

Caddy is a web server like nginx. It is here for one thing: it gets the certificate for HTTPS by itself and renews it, without any file to configure
it and without a second program. What to settle before: [docs/security.md](../docs/security.md).

> **Untried so far:** a real server, a certificate for a real name, and the workflow that publishes the image. Tried with every
> `./check.sh e2e`, here and on GitHub: the same two containers on one's own computer.

**Once**

1. A server with Linux on x86-64 and [Docker](https://docs.docker.com/engine/install/), and the ports 80 and 443 open. The smallest one will do:
   with 30 tables on one processor 95 of 100 commands were done within 0.07 s, and both containers took 100 MB. The name (DNS) has to lead
   there before the first start.
2. An image: a git tag like `v1` makes one; for a try also *Actions → Publish the image → Run workflow* on GitHub, as `latest-<branch>`. A new
   package is private: make it public in its settings, or let the server log in with a token that may only read packages
   (`docker login ghcr.io`).
3. On the server, in a folder of its own:

   ```
   curl -fO https://raw.githubusercontent.com/jjermann/sidibarrani/v1/deploy/compose.yaml
   echo "SITE=sidi.example.ch" > .env
   echo "IMAGE=ghcr.io/jjermann/sidibarrani:v1" >> .env
   docker compose up --detach --wait
   ```

   The last command ends once the site answers over HTTPS, and fails after some minutes if it does not: then `docker compose logs web` says why,
   mostly a name that does not lead here yet or a closed port. For a try with `latest-<branch>` the branch stands in place of `v1`. That it can be
   reached from outside only a phone without the WLAN at home can tell.

**From then on,** in the same folder:

| | |
| --- | --- |
| Update; running games with friends end | the new tag into `.env`, `compose.yaml` once more as above, then `docker compose up --detach --wait --pull always` |
| Back to an earlier version | the same with its tag |
| Look at the logs | `docker compose logs --follow server`; without `server` also those of Caddy, which notes "aborting with incomplete response" whenever somebody leaves a table |
| Is everything running? | `docker compose ps` says "healthy" |
| Stop | `docker compose down`; the certificate stays |

After a crash or a restart of the computer both come back by themselves. Each keeps at most 100 MB of logs.

## What can be set

Nothing has to be but the two lines above. They are read by Docker Compose, from `.env` beside `compose.yaml`, which git ignores:

| In `.env` | |
| --- | --- |
| `SITE` | the name of the site; without it `localhost`, with a certificate that only this computer trusts |
| `IMAGE` | the image with its tag; without it one that was built here: `docker build --tag sidibarrani:local .` |
| `HTTP_PORT`, `HTTPS_PORT` | other ports than 80 and 443, for a try |

What the game itself can be told stands in `RoomOptions.cs`, each with its usual value. To change one on a server, put it into a file
`compose.override.yaml` beside the other, which Docker Compose reads by itself and no update touches. There are no secrets.

```yaml
services:
  server:
    environment:
      Rooms__ListsNewRooms: 'true'
```
