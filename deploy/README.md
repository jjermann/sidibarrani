# Putting it online

One small Linux server, a name that leads to it, and two containers (`compose.yaml`): Caddy, which gets the certificate for HTTPS by itself, and
our server behind it. The server hands out the whole app: under `/` the half for friends, under `/app/` the one for playing alone. What to settle
before: [docs/security.md](../docs/security.md).

> **Untried so far:** a real server, a certificate for a real name, and the workflow that publishes the image. Tried with every
> `./check.sh --e2e`: the same two containers on one's own computer.

**Once**

1. A server with Linux on x86-64 and [Docker](https://docs.docker.com/engine/install/), and the ports 80 and 443 open. The smallest one will do:
   with 30 tables on one processor 95 of 100 commands were done within 0.07 s, and both containers took 100 MB. The name (DNS) has to lead
   there before the first start.
2. An image: a git tag like `v1` makes one; for a try also *Actions → Build and publish the image → Run workflow* on GitHub, as
   `latest-<branch>`. A new package is private: make it public in its settings, or let the server log in with a token that may only read
   packages (`docker login ghcr.io`).
3. On the server:

   ```
   git clone https://github.com/jjermann/sidibarrani.git
   cd sidibarrani/deploy
   echo "SITE=sidi.example.ch" > .env
   echo "IMAGE=ghcr.io/jjermann/sidibarrani:v1" >> .env
   docker compose up --detach
   ```

**From then on,** in the folder `deploy`:

| | |
| --- | --- |
| Update; running games with friends end | the new tag into `.env`, then `git pull && docker compose pull && docker compose up --detach --force-recreate` |
| Back to an earlier version | the same with its tag |
| Look at the logs | `docker compose logs --follow server`; without `server` also those of Caddy, which notes "aborting with incomplete response" whenever somebody leaves a table |
| Is everything running? | `docker compose ps` |
| Stop | `docker compose down`; the certificate stays |

After a crash or a restart of the computer both come back by themselves. Each keeps at most 100 MB of logs.
