# Security

Who is trusted with what, what stops whom and where, and which risks we take on purpose. Written for whoever reviews the app or puts it online.
Identity, headers, limits and hosting do not change without this page.

**There is little to protect, and that is the first protection:** no accounts, no passwords, no money, no database. What counts is that nobody
sees the cards of others, that nobody takes over the server, and that friends can play when they want to.

## Who is trusted with what

| Who | Can | Trusted with |
| --- | --- | --- |
| Anybody who finds the address | open tables; see those that somebody shows on the start page, with the names there, and sit down at them before a game | nothing: whatever they send may be wrong or meant badly |
| Somebody with the link or the code of a table | see who plays, take a free seat before a game | not disturbing. A table is hidden until somebody shows it, and until then the code is the only key |
| Somebody with a seat | change the rules, the pace and the AIs, show the table, let an AI stand in for somebody who is away | being a friend, but not with the cards of the others |
| Whoever runs the site | the server, its logs, the GitHub account the image comes from | everything |

What is known about people, and how long:

| Where | What | Until |
| --- | --- | --- |
| Memory of our server | the name typed at a table, and the game | twelve hours after the last one has gone, or a restart |
| The browser | a cookie with a random number, which keeps the seat; name, the codes of two tables, what was chosen last, and the running game alone | a year; the rest until it is deleted there |
| Caddy's log | IP address, browser and table whenever somebody leaves a table, and requests that failed | 100 MB are full, the oldest goes first |

Nothing goes to others: no statistics, no fonts or scripts from elsewhere.

## What each layer enforces

**Caddy** (`deploy/compose.yaml`) is the only thing that can be reached from outside, on the ports 80 and 443. It speaks HTTPS, renews the certificate by itself
and leads everybody from HTTP to HTTPS. It tells our server how a request came in, and ignores what a visitor claims about that.

**The server** decides everything; the app only draws. What somebody may do and see is decided in `src/SidiBarrani.Rooms` and
`src/SidiBarrani.Game`; who they are, what is read and what a page may load, in `src/SidiBarrani.Server`.

- **Who somebody is** (`Person`): a random number in a cookie. No script can read it, it only travels over HTTPS, and other sites cannot use it.
  Nobody else ever sees it, they only see the seat.
- **What they may do** (`Room`, `Round`): every command is checked there, whatever the app would have offered.
- **What they see** (`GameView`, `RoomScreenMapper`): their own cards and what lies openly on the table. What is not in there is never sent.
- **What it reads** (`Program.cs`): requests up to 16 KB. What lacks something or is of the wrong kind is refused before a table hears of it.
- **How much there can be:** 200 tables (`RoomRegistry`), and for all AIs together half of the processors, or the only one there is (`Workers`).
- **What a page may do** (`AppFiles`): load only what comes from our server, so a script that somebody has smuggled in does not run; not appear inside
  another page; not tell other sites the address of a table. For a year a browser then only comes by HTTPS. Below `/app/`, and only there, a page
  may also run WebAssembly (`'wasm-unsafe-eval'`), because the offline half brings the C# along.

**The app** shows names as text, never as part of the page, and knows no secret.

**The containers.** Our server runs as a user without rights, and its image holds no secret. Caddy runs in the official image as it comes, as
root inside its own container.

**The offline half** asks a server only whether there is one, and nothing of a game leaves the device. Nobody else's words ever get
there, so there is nobody who could smuggle something in: that counts where its files come from GitHub Pages, which sends no page policy along.
Whoever may publish them decides what runs on every device that has the app: that is one more reason for the two factors below.

**What runs there** has exact versions. Dependabot proposes newer ones every week and security fixes for packages at once; for .NET and Caddy
themselves there are only the weekly ones. What ships does not build with a .NET package that has a serious known hole. The image is made by GitHub, on
a tag or by hand.

Tests hold this: `ServerTests` the headers of both halves and broken requests, `RoomRegistryTests` and `WorkersTests` the limits, `ScreenTests`
and `GameTests` what each seat sees. On GitHub every end-to-end flow with the server runs through Caddy as in operation, and everywhere it fails on whatever the browser
refuses to a page.

## Risks we take

| Risk | Why we take it | What would change that |
| --- | --- | --- |
| A stranger opens tables until there are 200, and for twelve hours nobody else can. The address is no secret: every certificate stands in a public list | Nothing is lost by it. A restart clears them away, and the running games with them | It happens: a password for opening a table, not for joining one |
| A stranger sends thousands of requests and makes everything slow. There is no limit for each visitor | Nobody gains anything by it | It happens: such a limit, in our server |
| Somebody guesses the code of a table. There are 890 million: with ten tables and a thousand tries a second it takes a day | They find a seat at a table of strangers, and no cards but their own | Uninvited guests: longer codes, or somebody at the table lets them in |
| Whoever uses the same browser has the same seat, and who loses the cookie loses the seat | No account and no password is the point of it | A second device or results over the years are wanted: a login, in `Person` alone |
| Anybody can take any name | One knows one's friends | Strangers play here |
| A fix for .NET or Caddy only arrives when somebody updates, and nobody is told when the site is down | One person looks after it | Others rely on it |

## Before it goes online

1. **The address is final.** With another one everybody loses name, seat and the icon on the home screen, and for a year browsers insist on HTTPS
   at the old one.
2. **GitHub:** two factors for the account, because what it publishes runs on the server; Dependabot alerts and security updates switched on.
3. **The server:** login with a key only, security updates of the system by themselves, no open ports but 22, 80 and 443.
4. **The commit** that is published has passed `./check.sh e2e`.
5. **After the first start:** the browser shows no warning, `http://` leads to `https://`, and a round on a phone, without the WLAN at home, works.

Then once a month: merge what Dependabot proposes, publish an image, update ([deploy/README.md](../deploy/README.md)). The skill `/security-audit` compares the app with
this page.
