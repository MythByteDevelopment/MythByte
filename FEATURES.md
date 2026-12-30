# Features

## Foundation
- Layered `MythByte.slnx` solution with Backend, Game, Client, Tests and Tools solution folders
- Strict project references per the dependency rules in `MythByteDevelopment.md`, checked by a unit test
- `MythByte.Rules` project for pure game rules, used by the server, the client and the tools, with an `IRandomSource` interface so every rule can be tested with fixed results
- `Dependencies` class with a `RegisterX()` entry point per project; short `Program.cs` checklists
- Shared base types: `ApiResponse<T>`, `Roles`, `Permissions`, `FieldLimits`, `AppVersion`
- xUnit + Moq test projects (1486 tests)
- `Directory.Build.props` with .NET 10, nullable, and version `0.0.0-dev` for local builds
- CI: every pull request to `main` is restored, built and tested by GitHub Actions
- Releases: publishing a GitHub release builds, tests and pushes the API and game server images to GHCR and attaches Windows and Linux client and map editor packages, the Linux launcher and the Windows installer
- `GET /api/system/version`; the client shows its version on the title screen and in the window title
- GitHub teams (Admins, Developers, Pixel Artists, Testers) with repo and board roles, `CODEOWNERS` and a protected `main`
- Releases posted to the Discord releases channel; publishing images and client packages waits for an Admin approval (`release` environment)
- Dependabot (NuGet and Actions, weekly and security fixes), secret scanning with push protection and CodeQL
- Pull requests labelled by changed paths (not those from forks); generated release notes grouped by label; CI and release failures posted to Discord
- Issue templates (Bug, User story, Task), a pull request template, `CONTRIBUTING.md` and an all-rights-reserved `LICENSE`

## Database
- PostgreSQL 18 with EF Core `MythByteDbContext`; the API creates the database and applies migrations on startup
- Development database with one command, `docker compose up -d db` (`127.0.0.1:5432`, connection string in `appsettings.Development.json`)
- Usernames and emails are unique ignoring case, enforced by the database through computed lower-case columns
- `Entity` base class with Guid id and UTC `CreatedAt` / `UpdatedAt` / `DeletedAt`, stamped on save; deletes become soft deletes and a query filter hides them
- Generic `IRepository<T>` in Domain with `Repository<T>` in Infrastructure, registered as an open generic
- `DatabaseOptions` (`ConnectionString`, `MigrateOnStartup`, `SeedDemoData`) validated on start
- Migration history table `Migrations`, `EnableRetryOnFailure`; only the API migrates at startup
- Seeding from `UseSeeding` / `UseAsyncSeeding`, only with `SeedDemoData` on (development), and only into empty tables
- First migration `InitialCreate`
- CI and release workflows test migrations against a real PostgreSQL 18 service container; these tests are skipped locally unless `MYTHBYTE_TEST_POSTGRESQL` is set

## Game content
- Game content as versioned JSON data files in `src/MythByte.Infrastructure/Content` with a JSON schema per file in `Content/Schemas` (`$schema`, `schemaVersion`, `items` with a stable `key`)
- Content is loaded and validated when the API and the game server start; they refuse to start with every problem listed by file, item, key and field (missing files, invalid JSON, unknown properties, unsupported schema versions, duplicate keys, invalid values)
- The API syncs content into the database after migrating on every start: new items added with a fixed Guid from their key, changed items updated, re-added soft-deleted items restored, removed items kept
- Names and descriptions are text keys that must exist in English, checked on start
- `Skills` table (key, name key, description key, effect, power, priority, basic) with a unique key, migrations `AddSkills` and `UseTextKeysForSkills`, filled from `skills.json` with the basic skills Attack, Block, Heal and Slow

## Texts and languages
- Every text in the client screens comes from JSON language files in `src/MythByte.Shared/Languages`, one folder per language; English is included and is the fallback
- `ILocalizer` in the client looks texts up by key, fills placeholders like `{min}`, falls back to English and logs a missing text once
- A new language only needs a new folder; `Client:Language` selects it
- API errors carry `messageKey` and `messageArguments` next to the English message, so the client can show them in the player's language
- Language files are validated on start (keys, empty texts, duplicates) with every problem listed; tests check that every key used in code has an English text
- Words can be bold and a coin, heart, star or arrow can stand inside a sentence, with markers in the language files; text typed by players is never read as a marker

## Accounts
- `Users` table (username, email, BCrypt password hash, role) with unique username and email, migration `AddUsers`
- `POST /api/auth/register`, `POST /api/auth/login` (username or email) and `GET /api/auth/me`, returning a JWT with NameIdentifier, Name and Role claims (HmacSha256, no clock skew)
- Username, email and password strength rules in Shared `AccountRules`, checked by the API and the client
- Roles `Player`, `Moderator`, `Developer` and `Admin`; new accounts get `Player`; `Permissions` role lists used in `[Authorize(Roles = ...)]`
- `ApiResponse` envelope for every failure: 400, 401, 403, 404, 409, 429 and 500 (logged, generic message), through `GlobalExceptionHandler`, JWT `OnChallenge`/`OnForbidden` and the rate limiter's `OnRejected`
- Rate limiter: 50 requests per minute per user, IP for anonymous requests; forwarded headers for nginx
- Login lockout: 5 failed logins for a username or email within 15 minutes lock it for 15 minutes, reset on success, logged, with the same response for unknown accounts (`LoginLockoutOptions`)
- Separate login limit of 10 requests per minute per IP
- Swagger with Bearer authorization in Development
- An admin sets the role of another account with `PUT /api/accounts/{username}/role` or `MapTool set-role`
- Seeded development accounts `player`, `moderator`, `developer` and `admin` (`@example.com`, password `Demo1234`)
- Client log in and create account screens with text fields, client-side checks and API messages; token kept in memory

## World storage
- `WorldDocuments` table (migration `AddWorldDocuments`) for maps, quests and dialogs as JSON, with version, last editor and soft delete
- `/api/world/{map|quest|dialog}` to list, open, create, save, rename, delete and bring back, only for developers and admins (`Permissions.Developer`)
- Live editing over SignalR (`/api/world/live`, `Permissions.Developer`): small operations for tiles, objects, map settings and quest and dialog nodes, put in order by the server; the last edit wins
- Edits are saved every 2 seconds and when the API stops; edits that were lost in a crash are sent again by the map editors
- History of every edit with person, time, old and new value (`WorldChanges` and `WorldEdits`, migration `AddWorldHistory`), with endpoints for the list, one tile or object, blame, deleted objects and a revert preview (`Permissions.Developer`)
- Names and content are validated (JSON object, 8 MB, maps up to 500 x 500 tiles)
- `MapTool import-maps` uploads the maps from `Content/Maps` once and skips the ones already on the server

## Bug reports
- Report a bug in the pause menu, only for logged-in players: title, description and category, usable with keyboard and gamepad
- Username, version, map, position and a screenshot of the world are added automatically; the form says so, and the email address and account id are never in the post
- `POST /api/bug-reports` (`Player` policy) saves the report in the Discord outbox; the bot posts it in the bug-reports forum with the tag Open
- One report per account per 5 minutes (`BugReports:MinutesBetweenReports`); invalid reports do not count
- Confirmation as soon as the report is saved, also when Discord is down

## Client
- MonoGame DesktopGL client on the generic host, Windows and Linux, fixed 60 FPS
- 1920 x 1080 render target scaled with point sampling and letterboxing; resizable window
- Action-based input for keyboard and gamepad (arrows/WASD, Z/Enter, X/Escape, D-pad/stick, A, B/Start)
- Full gamepad support: every screen can be used with a gamepad only, and the focused item is always highlighted
- On-screen keyboard for text fields when a gamepad is used (letters, digits and symbols, upper and lower case, delete, space, done)
- Button prompts that switch between keyboard keys and gamepad buttons, depending on which was used last; PlayStation controllers are detected and show their own symbols, other controllers show A, B, X and Y
- Screen stack with fade transitions: title, log in, create account, connecting, update needed, world and pause menu
- Connects to the game server after logging in; an outdated client gets an update screen that starts the launcher
- Tiled JSON maps (`.tmj`, external `.tsj` or embedded tilesets) read with a `System.Text.Json` source generator by a shared `TiledMapReader` that the game server can use too
- Ground and decoration layers drawn at 64 px tiles, only the visible part of the map
- Map tiles stay correct when a tileset is reordered: maps store the `name` of each used tile (`tileNames:<tileset>` property), `TiledMapReader` remaps tiles by name and fails with the map, tileset, name and positions when a name no longer exists
- `tools/MythByte.MapTool` `sync-names` command writes or refreshes the `tileNames` properties and, with `--rewrite-ids`, rewrites a map's ids to the new tileset order (keeps Tiled's formatting and flip flags)
- Tiles bigger than the map grid (64 x 128, 128 x 64, 128 x 128) drawn at full size, anchored at the bottom-left of their cell like Tiled; big tiles just outside the view whose artwork reaches into it are drawn too
- Camera that follows the player and stays inside the map (small maps are centred)
- Local collision from the collision layer; placeholder player marker moves one tile per key press
- Small 36 x 24 start map for testing: three houses, a square, a pond, trees and tall grass, with collision and encounter tiles
- Grass area tilesets in `Tilesets/Outdoor/Grass`, one sheet per artwork size: `grassarea_64x64` (ground, path and water pieces, small objects), `grassarea_64x128` (birch, dead, small oak and pine trees), `grassarea_128x64` (logs) and `grassarea_128x128` (big oak); every tile has a `name` property
- Pixel fonts from PNG sheets with a data file in `Content/Fonts`, also used by the launcher: Evershore Regular for text and Evershore Bold for titles and bold words, with lowercase, keyboard symbols and Western European accents
- Letters have their own width; wrapping, centring, text fields and the caret follow it
- A missing or invalid font file stops the start with a list of every problem; a character that is not in the font shows as a box and is logged once
- Sober medieval colour palette

## Launcher
- `MythByte.Launcher` (Windows and Linux) checks the latest GitHub release, ignores pre-releases and shows the installed and the new version
- Downloads the client package for the platform with progress, checks its `.sha256` and only then installs it
- Swaps the client folder safely: a failed or cancelled update keeps the old client, a new version that does not start is rolled back and an interrupted update is repaired on the next start
- `MythByte-Setup.exe` installs the launcher on Windows without administrator rights, with a Start menu entry, an optional desktop shortcut and an uninstaller; tested on Windows for every pull request and release
- Client, launcher and map editor packages are one program file with a few folders instead of more than 200 loose files
- Starts the game by itself, also without internet; window in the game's pixel style for keyboard, mouse and gamepad

## Map editor
- `tools/MythByte.MapEditor`: map builder that reuses the client's rendering and input and edits the maps on the server through the API; built and tested in CI
- RPG Maker-style layout: menu bar, icon toolbar, tile palette with tabs on the left, map list below it, map with scroll bars on the right
- Download for Windows and Linux on every release, without .NET or Git, with the tilesets, sprites and shared stamps inside
- Updates itself: an Update button on the login screen downloads, checks and installs the new version and restarts; the previous version is kept as a backup
- Login screen that hides everything until a developer or admin logs in; the account is shown at the top right
- Normal font, icons and a neutral dark theme instead of the game's pixel style
- New, open, save as copy, rename, delete and bring back maps on the server; no Save button, every change is saved by itself
- Edit a map with several people at the same time: changes are visible to everyone right away, with a list of who is there and everyone's cursor, layer and name in their own colour
- Undo and redo change only your own edits and never the newer work of someone else
- History tool: who changed a tile or object and when, a list with filters on person, date, layer and area, and the map coloured per person
- Turn back one change, everything of a person in a period or an area, with a preview on the map; newer changes stay unless you choose otherwise, and turning back can be undone
- Deleted objects can be found and brought back
- Without a connection you keep working; the editor reconnects by itself, sends the waiting changes and keeps them on the computer if you close it first; an expired login is asked again
- Warning when your tilesets are older than the ones a map was saved with
- Palette with every tileset as a folder tree, tiles labelled with their `name`; a `.tsj` is created for a new PNG and tilesets are added to the map on first use
- Pencil, rectangle, flood fill, eraser and pick on Ground, Decoration, Collision and Encounter; collision and encounter overlays, spawn point, grid, pan and zoom
- Multi-tile stamps from the palette or copied from the map with the right mouse button, saved per tileset
- Map objects placed and edited by double-click, with properties: NPC spots, doors, map transitions, signs, healing centers, shops, spawn points and sprites
- Undo and redo for every edit
- `TiledMapWriter` saves Tiled JSON and keeps everything the editor does not know (flip flags, extra layers, object shapes, custom properties); `TiledMapReader` also reads object layers
- Reordered and grown tilesets are remapped by name; tiles whose name is gone are listed with their positions and kept until fixed

## Game server
- Headless game server on the generic host with `GameServerOptions` (port 7780, 20 Hz, 50 players, disconnect timeout)
- LiteNetLib UDP transport for server and client in `MythByte.Networking`
- Connect handshake with protocol and client version; outdated clients get "Update your client to vX.Y.Z."
- Connection manager with small network ids, max players, timeouts and a shutdown message for connected players
- Packet contracts for every packet category (connection, player, world, entities, encounter, battle, team, appearance, interaction, inventory, trade, social) with a `PacketType` byte, in Shared
- Binary packet serialization in Networking with a 2048-byte size limit; oversized, malformed and unknown packets are dropped and logged
- `Validate()` per packet, run before every handler; invalid packets are dropped and logged
- Server-only packets sent by a client are dropped; movement is sent unreliable sequenced, everything else reliable ordered
- Per-connection packet rate limit (60/s): extra packets are throttled and a client that keeps flooding for 3 seconds is kicked

## Battles
- `BattleRules` in `MythByte.Rules` resolves a turn: catch, run and items first, then skills by priority and speed, with a 50/50 roll on a speed tie
- Attack, Block (the whole turn), Heal and Slow, with HP and speed kept within their limits
- Catch chance from HP, level difference, catch rate and net; run chance from HP and speed
- Catch and run factors in `GameRulesOptions`, checked when the game server starts; formulas and examples in `BATTLE_README.md`

## Hosting
- Docker Compose deployment in `deploy/` for `/opt/mythbyte`: internal PostgreSQL 18, API on `127.0.0.1:5390` and game server on UDP 7780, with health checks and start order database, API, game server
- All settings and secrets as variables in `deploy/.env.example`; Compose refuses to start without `DB_PASSWORD` and `JWT_KEY`
- Nginx site for `api.mythbyte.nl`; the released client connects to it and local development keeps using `https://localhost:7390/`
- The rate limiter uses the real player IP and ignores spoofed `X-Forwarded-For` values
- Automatic updates: `deploy/update.sh` on a systemd timer (every 5 minutes) installs the latest release, backs up the database first (`pg_dump`, restore tested in CI against a real PostgreSQL) and checks `/api/system/version` and the game server
- A failing release is rolled back (images and database) and skipped next time; an update interrupted by a power loss is finished on the next run
- `update.sh vX.Y.Z` pins a version, `update.sh latest` unpins and retries a failed release
- Updater tests with stubs (23 scenarios) and shellcheck in CI

## Discord bot
- `DiscordOutbox` table (migration `AddDiscordOutbox`) and `IDiscordOutbox` for the API and the game server, which never call Discord themselves
- `tools/MythByte.DiscordBot` posts new messages within 10 seconds as embeds with fields and an image, or as forum posts with tags
- Channel id and on/off per message type in the bot options; messages for a channel that is off are skipped
- Retries with backoff and an error in the log after the last attempt; messages wait while Discord is down and are never posted twice
- Rate limit per channel; player names only when the profile is public
- Runs in the Docker Compose stack (profile `discord`), with the token from the server `.env`

# To-do

## Bugs and fixes

## Client
- [ ] Single-player movement and following companion (US09)

## Networking
- [ ] Server-authoritative movement and synchronization (US12)

## World
- [ ] Day/night cycle (US51)
- [ ] Region-bound companions (US52)
- [ ] Housing area (US53)
- [ ] House customisation (US54)
- [ ] Tavern rooms (US56)
- [ ] Fast travel (US57)
- [ ] Own starting area for every race: town, route and cave (US26 for the first race, US182 for the other two)
- [ ] NPC races, also races that players cannot choose (US184)

## Map editor
- [ ] Shared maps, quests and dialogs on the server, with a Developer role (US185)
- [ ] Publish button that brings maps to the game without a release; maps leave Git (US186)
- [ ] Automatic and named map backups with restore (US189)
- [ ] Developer notes on the map with replies, resolve and assign (US190)

## Companions
- [ ] Companion box (US55)
- [ ] Companion types and type chart (US60)
- [ ] Companion rarities (US61)
- [ ] Unique skills and learn sets (US62)
- [ ] Companion accessories (US63)
- [ ] Companion auras (US64)
- [ ] No starter companion: catch your first companion alone (US75)

## Content
- [ ] World quests (US58)
- [ ] Backstories: three per race, chosen in the character creator (US179)
- [ ] Intro quest per backstory and NPCs that react to it (US181)

## Battles
- [ ] Raid battles (US59)
- [ ] Skill-based battles (US65)
- [ ] Freeze frame on battle actions (US66)
- [ ] Battle without a companion (US76)

## Economy
- [ ] Nets and net launchers (US67)

## Character
- [ ] Three player races, designed by the team (US177), with their own body sprites (US178)
- [ ] Choose race and backstory in the character creator (US180)
- [ ] Race abilities in the world and in battle (US183)
- [ ] Multiple characters per account (US68)
- [ ] Character levels and boosts (US69)
- [ ] Melee accessories (US77)

## Platforms
- [ ] Mouse control (US71)
- [ ] Mobile support (US72)
- [ ] Offline singleplayer (US73): encrypted `.save` files, synced between devices through the API

## Admin
- [ ] Admin tools (US78)

## Security
- [ ] Per-player snapshots (US154)
- [ ] No early results for encounters, catches and battles (US155)
- [ ] Concurrency for currency, items and companions (US156)
- [ ] Range and ownership checks on packets and requests (US157)
- [ ] Disconnects never undo a result (US158)
- [ ] Reward rate anomalies (US160)
- [ ] Bot input detection (US161)
- [ ] Roll back a cheater's gains (US162)

## Not yet issues
Ideas from the plan that are not GitHub issues yet.

- [ ] Write a lot of lore: world history, regions, companions, NPCs and the main storyline (`Lore.md`)
- [ ] Test server: a separately hosted instance (game server, API and database) only reachable for testers, developers and admins, to try new versions before they go live
