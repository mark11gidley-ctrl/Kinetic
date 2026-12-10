# Hosting and multiplayer

All game participants must use Kinetic 1.1 / protocol 8. The relay also uses protocol 8. This version cannot connect to 0.3, 0.4, 0.5, 0.6 or 1.0 game clients.

## Direct LAN

1. Host: choose map, mode and rules before opening a lobby.
2. ONLINE: leave relay off, generate a room code and choose HOST LAN / DIRECT.
3. Find the host machine's local IPv4 address (Windows: `ipconfig`). Guests enter it, optionally with `:7777`.
4. Guests enter the same room code, JOIN, then I AM READY.
5. Host starts the round. If a firewall prompt appears, allow the game on your intended private network.

UDP 7777 is the default direct game port. The CLI can change it. Direct internet connections require a reachable host address and network configuration outside this project; use the relay when clients cannot reach one another directly.

## Self-hosted internet relay

The relay needs one machine with Node 22+ and a reachable IPv4 endpoint. It has no third-party npm packages.

```sh
cd Relay
node start-relay.mjs
```

Linux example with configuration:

```sh
BIND=0.0.0.0 PORT=7778 node start-relay.mjs
```

Windows PowerShell:

```powershell
$env:PORT = '7778'
node .\start-relay.mjs
```

Make UDP 7778 reachable on the server's network/firewall. The relay is a UDP process, not an HTTP website; ordinary static web hosting cannot run it. Keep it running for the session. Deployment, public addressing, service supervision and any server costs are the server operator's responsibility.

In the game, both host and guests:

1. Enable Use internet relay.
2. Enter the reachable server hostname/IP and port, e.g. `your-server.example:7778` (replace this placeholder).
3. Enter the same generated 6â€“16 character room code.
4. The game host chooses HOST RELAY ROOM first; guests choose JOIN RELAY ROOM and ready up.

Clients and the game host send outbound packets to the relay. The relay forwards guest input to the host and host state to guests. It is not a game simulation server. A room can have one host endpoint and up to 12 guest endpoints; the game's total 12-runner cap still applies. Empty/stale registrations expire after 30 seconds without traffic. Room codes should be shared with the intended group. Tokens and traffic are not encrypted; this is a friends-session prototype, not a production authenticated service. The relay keeps room/endpoint state in memory only and does not persist player records.

## Dedicated game host

Build a Windows player or Linux dedicated-server player through the Unity menu. The headless flag selects the server behavior inside the game: no local runner, bots fill the starting roster, ready players replace bots, rounds auto-start when ready, and finished rounds return to a rotating-map lobby after ten seconds.

Windows build:

```powershell
.\Builds\Windows\ParkourTagArena.exe -batchmode -nographics -arena-server -arena-port 7777 -arena-code RUNNERS -logFile dedicated-server.log
```

Linux dedicated build:

```sh
./Builds/LinuxServer/ParkourTagServer -batchmode -nographics -arena-server -arena-port 7777 -arena-code RUNNERS -logFile dedicated-server.log
```

Dedicated game host using the relay:

```sh
./Builds/LinuxServer/ParkourTagServer -batchmode -nographics -arena-server -arena-relay your-server.example:7778 -arena-code YOURCODE -logFile dedicated-server.log
```

Replace endpoint/code placeholders. Do not pass `-quit`: the server needs to keep running. Unity's platform build module and a valid editor setup are required to produce these builds. None were produced or launched during this update. `Start-Dedicated-Windows.cmd` is a template for an already-built Windows output.

## Reconnects, latency and party lifecycle

- New guests join only in the lobby; bot slots are replaced before roster growth.
- Disconnected guests become bots after the configured client timeout.
- The game process retains a random reconnect token. Rejoining the same still-running host can reclaim the original slot; closing the game loses the token.
- Rematches keep network peers and tokens, clear ready states and reset round state. Guests ready again before the host starts.
- A client menu does not pause a network match. Solo pause does stop gameplay and cooldown clocks.
- Ping is an application round-trip measurement. It is displayed to guests, along with traffic counters.
- The transport rejects stale/duplicate sequenced input and mismatched game sessions. The relay restricts guest traffic to its host and checks room ownership, packet size, occupancy and per-endpoint message rates.
- There is no client prediction/reconciliation, public matchmaking, voice chat, accounts, host migration, end-to-end encryption or production anti-cheat.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Room unavailable | Start HOST RELAY ROOM first; check code and relay endpoint. |
| Room already exists | Generate another code, or wait for the inactive room to expire. |
| No host response | Match protocol/version, host address/port, selected direct/relay mode, room code and UDP firewall rules. |
| Waiting for players | Each connected guest must click I AM READY; host can disable that requirement before hosting. |
| Cannot join during round | Wait for lobby or reconnect using the same running game process. |
| High delay | Check guest-to-relay and relay-to-game-host latency; transport interpolation cannot eliminate network travel time. |
| Dedicated build fails | Install the correct Unity Dedicated Server platform module and inspect the Unity build log. |

## Optional container deployment

A Dockerfile and Compose template are included in Relay. On a server with Docker and Compose installed:

```sh
cd Relay
docker compose up -d --build
docker compose logs -f
```

This template maps UDP 7778 and runs the Node process as a non-root user with a read-only container filesystem. The image must be pulled/built on that server; the container template was not executed in this workspace. External host/network firewall rules still apply.


## Finale recipes, voting and series

Before hosting a procedural map, configure its seed/count/style in WORKSHOP and select BUILD & PLAY. Match settings carry the recipe; a client rebuilds when recipe or lighting values change, including when the map ID is unchanged. This avoids sending whole geometry files as UDP packets.

Results offer three candidate maps. The host and each connected guest can cast one ballot; changing a vote replaces it. Counts synchronize in snapshots and guest ballots retry while results are shown. A disconnected guest's ballot is removed. Ties resolve to the first tied candidate. The interactive host uses NEXT VOTED MAP / KEEP PARTY, then guests ready again. Dedicated servers continue their timed rotation and do not automatically use the vote winner.

Series length is configured before hosting. Round wins synchronize with the results. They are session-local roster standings, not ranked account ratings. Reclaiming the same token slot retains wins; a new guest replacing a bot starts at zero. Disconnecting the host ends the party session.

Capture flag carriers/drops, orb availability/carry counts, zone exposure and cable indicators are synchronized. There is still no client prediction/reconciliation. These integrations require real Unity client playtesting in addition to the included pure rules and socket tests.

## Kinetic transport

Protocol 8 uses bounded Deflate snapshots (PTK8 prefix), with a 16,000-byte encoded limit and 48,000-byte decoded limit. All players and the relay must run matching Kinetic versions. The 24 skills, 22 modes, perks and shared skill fields are synchronized. Direct and relayed socket tests passed; two-PC Unity gameplay and public-internet deployment remain unverified.

Kinetic contact combat is optional and host-authoritative. Motor stance/ground/crouch, guard, shove pose and cooldown are synchronized. Physics playground props are offline only. See CONTENT-KINETIC.md.
