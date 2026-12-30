# MythByte

[![CI build and test](https://github.com/MythByteDevelopment/MythByte/actions/workflows/ci-build-test.yml/badge.svg?branch=main)](https://github.com/MythByteDevelopment/MythByte/actions/workflows/ci-build-test.yml)
[![Latest release](https://img.shields.io/github/v/release/MythByteDevelopment/MythByte?include_prereleases&sort=semver)](https://github.com/MythByteDevelopment/MythByte/releases)
[![License: all rights reserved](https://img.shields.io/badge/license-all%20rights%20reserved-6b6a64)](LICENSE)

Top-down multiplayer companion RPG in sober medieval pixel art: explore a shared world, catch companions, battle and trade. Built in C# with a MonoGame client, a LiteNetLib game server and an ASP.NET Core API.

The full blueprint is `MythByteDevelopment.md`; the full manual lives in the GitHub wiki.

## Projects

| Solution folder | Project | Purpose | References |
|---|---|---|---|
| Backend | `src/MythByte.Domain` | Entities, enums, repository and service interfaces | nothing |
| Backend | `src/MythByte.Application` | Services, validation, mapping | Domain, Rules, Shared |
| Backend | `src/MythByte.Rules` | Pure game rules and the `IRandomSource` interface, shared by the server, the client and the tools; no packages | Shared |
| Backend | `src/MythByte.Shared` | `ApiResponse<T>`, DTOs, packet contracts, `Roles`/`Permissions`, `FieldLimits`, `AppVersion`, language files | nothing |
| Backend | `src/MythByte.Infrastructure` | EF Core, repositories, hashing, game content data files and loader | Application, Domain |
| Backend | `src/MythByte.API` | REST API (accounts, characters, session tickets) | Application, Infrastructure, Shared |
| Game | `src/MythByte.Networking` | LiteNetLib transport and packet serialization | Shared |
| Game | `src/MythByte.GameServer` | Authoritative game server | Application, Infrastructure, Networking, Shared |
| Client | `src/MythByte.Client` | MonoGame DesktopGL game client (Windows and Linux) | Networking, Shared |
| Client | `src/MythByte.Launcher` | Launcher that installs, updates and starts the client (see Launcher) | Client, Shared |
| Tests | `tests/MythByte.UnitTests` | xUnit + Moq unit tests | Application, Client, DiscordBot, Domain, Launcher, MapEditor, MapTool, Shared |
| Tests | `tests/MythByte.IntegrationTests` | Integration tests | Application, DiscordBot, Infrastructure, MapEditor, Networking, Shared |
| Tools | `tools/MythByte.BotClient` | Headless bot client for load tests | Networking, Rules, Shared |
| Tools | `tools/MythByte.DiscordBot` | Discord bot that posts the outbox (see Discord bot) | Application, Infrastructure, Shared |
| Tools | `tools/MythByte.MapEditor` | Map builder (see Map editor) | Client, Launcher, Rules, Shared |
| Tools | `tools/MythByte.MapTool` | Command-line tool (`sync-names`, `import-maps`, `set-role`) | Shared |

Every project that registers services has a static `Dependencies` class with one `RegisterX()` entry point (`RegisterApplication`, `RegisterInfrastructure`, `RegisterNetworking`, `RegisterAPI`, `RegisterGameServer`, `RegisterClient`, `RegisterLauncher`, `RegisterBotClient`, `RegisterDiscordBot`, `RegisterMapTool`, `RegisterMapEditor`).

## Quick start

Requirements: .NET 10 SDK, Visual Studio 2022 17.14+ / Visual Studio 2026 or Rider, and Docker for the development database.

```
docker compose up -d db
dotnet build MythByte.slnx
dotnet test MythByte.slnx
dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>" --project src/MythByte.API
dotnet run --project src/MythByte.API
dotnet run --project src/MythByte.GameServer
dotnet run --project src/MythByte.Client
dotnet run --project src/MythByte.Launcher
dotnet run --project tools/MythByte.MapEditor
```

Local builds have version `0.0.0-dev` (`Directory.Build.props`); release builds get their version from the Git tag.

## Database

PostgreSQL 18 with EF Core (`MythByteDbContext` in Infrastructure). On startup the API creates the `mythbyte` database if it does not exist and applies all migrations, so no manual database step is needed. On the very first start it logs one failed connection, because the database is not there yet.

Start the development database (Docker Desktop on Windows, Docker on Linux) and run the API:

```
docker compose up -d db
```

`docker-compose.yml` defines the `db` container and `docker-compose.override.yml` (picked up automatically, development only) publishes it on `127.0.0.1:5432`, only for your own computer and without a password. `appsettings.Development.json` of the API, the game server and the Discord bot point at it. For another PostgreSQL server, set the connection string once in the user secrets, which the API and the game server share:

```
dotnet user-secrets set "Database:ConnectionString" "Host=<host>;Port=5432;Database=mythbyte;Username=<user>;Password=<password>" --project src/MythByte.API
```

Coming from SQL Server: remove an old connection string with `dotnet user-secrets remove "Database:ConnectionString" --project src/MythByte.API`. Reset the database with `docker compose down -v` and start it again.

- Settings: `Database` section (`ConnectionString` required, `MigrateOnStartup` default `true`, `SeedDemoData` default `false`; `true` in `appsettings.Development.json` of the API).
- Only the API migrates, at startup. The game server never migrates.
- Every entity inherits `Entity` (Guid `Id`, UTC `CreatedAt`, `UpdatedAt`, `DeletedAt`). The context stamps the timestamps on save and turns deletes into soft deletes; soft-deleted rows are hidden by a query filter.
- `IRepository<T>` (Domain) and `Repository<T>` (Infrastructure) are registered as an open generic.
- PostgreSQL sees upper and lower case as different. `Users` therefore has the computed columns `NormalizedUsername` and `NormalizedEmail` (lower case) with the unique indexes; look users up through `IUserRepository`, which uses them. Other text keys (content keys, world document names) are always lower case.
- Dates are `timestamp with time zone`; `UtcDateTimeConverter` turns every date into UTC on save and read.
- PostgreSQL cannot store the null character, so the API answers 400 to JSON text that contains it (`TextJsonConverter`).
- Migrations use the history table `Migrations` and failed connections are retried, so explicit transactions must run inside `CreateExecutionStrategy().ExecuteAsync(...)`.
- Seeders run from `UseSeeding` only when `SeedDemoData` is on, and `SeedIfEmpty` only fills empty tables (soft-deleted rows count as data). Never turn `SeedDemoData` on for the server.

New migration (read it before applying):

```
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> -p src/MythByte.Infrastructure -s src/MythByte.API -o Persistence/Migrations
```

## Game content

All game content is JSON data in `src/MythByte.Infrastructure/Content`, not code. Adding or changing content means editing a data file; no code change or migration is needed.

| File | Content | Schema |
|---|---|---|
| `skills.json` | Skills (the basic skills Attack, Block, Heal and Slow) | `Schemas/skills.schema.json` |

- Names and descriptions are text keys (`nameKey`, `descriptionKey`), not texts. The texts are in the language files (see Texts and languages); a key that does not exist in English is an error on start. The database stores the keys and the client translates them.
- Every file has `$schema` (editor autocomplete and checks in Visual Studio, Rider and VS Code), `schemaVersion` (currently `1`) and `items`. Every item has a stable `key` (lower case letters, digits and `_`); never rename a released key.
- The files are copied to the output of the API, the game server and the tests. The API and the game server load and validate them on start and refuse to start with a list of every problem (file, item, key and field), for example `skills.json items[2] (heal): power 150 must be between 1 and 100 for effect Heal.`
- On every start the API syncs the content into the database after migrating (also on the server, not only with `SeedDemoData`): new keys are added with a fixed Guid derived from the key, changed items are updated, soft-deleted items that are back in the data are restored. Items removed from a file stay in the database.
- Setting: `Content:Directory` (default `Content`, relative to the app folder).

How to add content is explained on the wiki page Game content.

## Texts and languages

Every text a player sees comes from a language file, never from code. The files are in `src/MythByte.Shared/Languages`, one folder per language, and are copied to the output of the client, the API and the game server. English (`en`) is the only language for now and the fallback for all others.

| File | Texts |
|---|---|
| `en/ui.json` | Screens, buttons and button prompts of the client |
| `en/messages.json` | Errors and rules from the API and the client's own checks |
| `en/skills.json` | Names and descriptions in `skills.json` of the game content |

**Add a text:** add a key with the English text to a file in `en`, for example `"pause.settings": "Settings"`. For a screen, add a constant to `UiTexts` and show it with `ILocalizer.Get(UiTexts.PauseSettings)`. For an error, add a `TextMessage` to `AccountMessages`, `ApiMessages` or a similar class and throw it with `TextErrors.Invalid`, `NotFound`, `Unauthenticated` or `TooManyRequests`. Placeholders are written as `{min}` and filled by name. The tests fail when a key in these classes has no English text.

**Add a language:** add a folder with the language code (for example `nl`) next to `en`, with files with the same keys; file names are free. No code change is needed. Select it with `Client:Language` in `src/MythByte.Client/appsettings.json` (default `en`). A text that the language misses is shown in English and logged once as a warning.

- Keys are lower case words with a dot between them (`login.title`), at most 100 characters, and unique within a language. Invalid language files stop the start with a list of every problem.
- A failed `ApiResponse` has the English `message` plus `messageKey` and `messageArguments`, so the client can show it in the player's language. For a key the client does not know it shows `message`.
- **Bold and icons:** write `[b]word[/b]`, `[coin]`, `[heart]`, `[star]`, `[left]`, `[right]`, `[up]` or `[down]` in a text. Only language files can use these markers: `Localizer` turns them into characters and removes such characters from placeholders, so text typed by players is never read as a marker. Text of other players that is drawn without a language file goes through `TextMarkers.Remove` first.
- The launcher uses the English language files for its button prompts; its own texts are still in the code. The reason on the update screen comes from the game server in English.
- The map editor and logs are for developers and stay in English.

## Fonts

The client and the launcher draw their text with pixel fonts from `src/MythByte.Client/Content/Fonts`. Every font is a PNG sheet with a data file of the same name.

| Font | Used for |
|---|---|
| `regular` | All normal text (Evershore Regular) |
| `bold` | Screen titles and words between `[b]` and `[/b]` (Evershore Bold) |
| `icons` | Coin, heart, star and arrows inside a sentence |

Capitals are 19 pixels high. Evershore has capitals, lowercase, digits, every keyboard symbol, the euro sign, curly quotes, dashes, the ellipsis and the accented letters of the Western European languages.

**Add a character:** draw it in white on the sheet and add a line to `glyphs` in the data file. No code change is needed. `x`, `y`, `width` and `height` are its place on the sheet and `baseline` is the number of rows above the baseline. `advance` is the distance to the next character and is the same as `width` when left out. With `"colored": true` it keeps its own colours instead of the text colour. A new icon also needs a name in `TextMarkers`.

- The files are read when the client or launcher starts. A missing or invalid file stops the start with a list of every problem.
- A character that is not in the font is drawn as a box and logged once.
- Draw text with `ICanvas.Text` and `TextCentered`, titles with `TitleCentered`. Letters have different widths, so measure with `ICanvas.MeasureText`. Normal text uses scale 2, titles scale 3 to 8.
- The map editor does not use these fonts (see Map editor).

## Accounts and login

The API handles accounts with JWT bearer tokens.

| Endpoint | Access | What it does |
|---|---|---|
| `POST /api/auth/register` | anonymous | Creates a `Player` account (`username`, `email`, `password`) and returns a token |
| `POST /api/auth/login` | anonymous | Logs in with `login` (username or email) and `password`, returns a token |
| `GET /api/auth/me` | `Permissions.Player` | Returns the logged-in account |
| `PUT /api/accounts/{username}/role` | `Permissions.Admin` | Sets the role of another account (`role`) |

- Usernames are 3 to 32 letters, digits or underscores; emails up to 254 characters; passwords 8 to 128 characters with an upper case letter, a lower case letter and a digit (`AccountRules` in Shared, used by the API and the client). Usernames and emails are unique, ignoring case; emails are stored in lower case.
- Passwords are hashed with BCrypt (work factor 12) behind `IPassword`.
- `TokenService` signs the JWT with HmacSha256 and the claims NameIdentifier, Name and Role; `ClockSkew` is zero. Settings in the `Jwt` section: `Key` (secret, at least 32 characters, never in a committed file), `Issuer` (`MythByte`), `ExpiryMinutes` (720). On the server set `Jwt__Key` in the environment.
- Roles `Player`, `Moderator`, `Developer` and `Admin`; new accounts are `Player`. `Developer` is for everyone who makes maps (see World storage); an account has one role, and `Admin` can do everything. Endpoints use `[Authorize(Roles = Permissions.X)]` with the role lists in Shared `Permissions`.
- Every response, including auth failures (401/403), rate-limit rejections (429), invalid requests (400) and server errors (500, logged, generic message), is an `ApiResponse` envelope. `GlobalExceptionHandler` maps `KeyNotFoundException` to 404, `ArgumentException` to 400 `AuthenticationException` to 401, `ConflictException` to 409, `TooManyRequestsException` to 429 and a request that is too large to 413.
- Rate limiter: fixed window of 50 requests per minute, per user id, or per IP for anonymous requests (`RateLimit` section: `PermitLimit`, `WindowSeconds`). Forwarded headers are on so the real player IP is used behind nginx.
- Login lockout (`LoginLockout` section): after 5 failed logins for a username or email within 15 minutes (`MaxFailures`, `WindowMinutes`), logins for it are refused with a 401 for 15 minutes (`LockoutMinutes`), also with the right password. A successful login resets the count. Unknown names get the same messages and lock the same way, so the response never shows whether an account exists. Every lockout is logged as a warning with the account id. The counts are kept in memory, so restarting the API clears them.
- `POST /api/auth/login` also has its own limit of 10 requests per minute per IP (`IpPermitLimit`, `IpWindowSeconds`), which counts successful logins too. On the server the values are the `LOGIN_LOCKOUT_*` variables in `.env`.
- Swagger (Development only) at `https://localhost:7390/api`, with an Authorize button for the Bearer token.

Development logins (seeded only with `SeedDemoData`, never on the server), all with password `Demo1234`:

| Username | Email | Role |
|---|---|---|
| `player` | `player@example.com` | Player |
| `moderator` | `moderator@example.com` | Moderator |
| `admin` | `admin@example.com` | Admin |
| `developer` | `developer@example.com` | Developer |

Demo accounts are only added to an empty database. A development database from before the `developer` account keeps working: log in as `admin`, or give another account the role.

**Give someone a role** (asks for the login of an admin):

```
dotnet run --project tools/MythByte.MapTool -- set-role <username> Developer
```

This changes the live server; add `--api https://localhost:7390/` for the local API. The new role works after logging in again. Taking a role away works when the person's current login expires (`Jwt:ExpiryMinutes`, 12 hours). You cannot change your own role.

The first admin on the server is set in the database:

```
cd /opt/mythbyte
docker compose exec db psql -U postgres -d mythbyte -c "UPDATE \"Users\" SET \"Role\" = 'Admin' WHERE \"NormalizedUsername\" = lower('<username>')"
```

## World storage

Maps, quests and dialogs are stored on the server in the `WorldDocuments` table, so the whole team works on the same version. The map editor uses it for maps; the quest and dialog editors come with US81 and US87. Maps are edited together live (see Live editing). The game keeps using the maps in Git until publishing exists (US186).

All endpoints need `Permissions.Developer` (developers and admins). `{type}` is `map`, `quest` or `dialog`.

| Endpoint | What it does |
|---|---|
| `GET /api/world/{type}` | List with id, name, version, last change and who made it; `?deleted=true` lists the deleted ones |
| `GET /api/world/{type}/{id}` | One document with its content |
| `POST /api/world/{type}` | Create (`name`, `content`) |
| `PUT /api/world/{type}/{id}/name` | Rename (`name`) |
| `DELETE /api/world/{type}/{id}` | Delete; can be brought back |
| `POST /api/world/{type}/{id}/restore` | Bring back |
| `/api/world/live` | Live connection (SignalR) for every edit |

- Names are lower case letters, digits, `-` and `_`, with `/` for folders, at most 100 characters and unique per type. A deleted document keeps its name.
- Content is a JSON object of at most 8 MB. A map is Tiled JSON (`.tmj`) of at most 500 x 500 tiles. Its tileset paths are always relative to `Content/Maps` itself (`../Tilesets/...`), also for a map in a folder, so renaming never breaks them.
- Every batch of edits raises `version`. Renaming does not.
- Renaming a map does not change the `targetMap` of doors in other maps.

### Live editing

Everyone who has a map open is connected to the SignalR hub `/api/world/live` (`WorldHub`, same `Permissions.Developer` policy, not rate limited). There is no endpoint to save a whole map: every change is a small operation.

| Hub method | What it does |
|---|---|
| `Join` | Open a document: returns its content, sequence number and the people who have it open |
| `Edit` | Send a batch of operations |
| `MoveCursor` | Show your cursor and layer to the others |
| `Leave` | Close the document |

- **Operations** (`LiveBatch` in Shared): tiles per layer as runs, whole objects and map settings. Quests and dialogs use `NodeEdits` (one node in the `nodes` object) and `FieldEdits` (any other field at the top level); their content has the form `{ "nodes": { "<id>": { ... } } }`.
- **Order:** the server gives every batch the next sequence number and sends it to the others in that order. The last edit on a tile, object, setting or node wins, so everyone ends with the same map.
- **Undo** is sent as a marked operation. The server skips the parts that someone else changed after the sender last heard from the server.
- **Tiles** are sent with their tileset and `name`, so two people with different versions of a tileset still see the same tile.
- **Saving:** open documents live in the memory of the API (`LiveWorld`) and are written to the database every 2 seconds when something changed, and when the API stops. If the API crashes, the map editors send what was not saved yet again. There can be only one API process.
- **Settings:** `LiveEditing:SaveSeconds` (2) and `LiveEditing:KeepMinutes` (10, how long a map that nobody has open stays in memory).

### Backups

A backup is a full copy of all maps, quests and dialogs (deleted ones are not in it), in the tables `WorldBackups` and `WorldBackupDocuments`. This comes on top of the database backup that the updater makes.

| Endpoint (`Permissions.Developer`) | What it does |
|---|---|
| `GET /api/world/backups` | List with date, reason (`Daily`, `Named`, `BeforeRestore`), name and who made it |
| `GET /api/world/backups/{id}` | What is in it |
| `GET /api/world/backups/{id}/documents/{documentId}` | One document of the backup with its content |
| `GET /api/world/backups/{id}/download` | `.zip` with `Maps/*.tmj`, `Quests/*.json` and `Dialogs/*.json` |
| `POST /api/world/backups` | Make a backup (`name`) |
| `POST /api/world/backups/{id}/restore` | Restore everything |
| `POST /api/world/backups/{id}/documents/{documentId}/restore` | Restore one document |
| `DELETE /api/world/backups/{id}` | Delete the backup for good |

- **Daily:** `DailyBackups` makes one after `DailyHour`, only when something changed since the newest backup. If the API was off at that time, it does so after the next start.
- **Restore:** saves the open maps, makes a `BeforeRestore` backup and puts the maps back in one transaction; when that fails, nothing changes. Map editors that have a restored map open load it by themselves (`Restored` on the live connection).
- **Everything:** maps get their old content and name back and deleted maps return. Maps made after the backup move to the deleted list; one that took a name the backup needs is renamed (`town_2`).
- **One map:** keeps the name it has now.
- **Clean up:** old backups are really deleted, not soft deleted, to free the space. The newest backup always stays.
- **Download:** unzip it in a `Content` folder to open the maps in Tiled or to import them with `import-maps`.

| Setting (`WorldBackups`) | Default | Meaning |
|---|---|---|
| `DailyHour` | 3 | Hour (UTC) after which the daily backup is made |
| `KeepAutomaticDays` | 30 | Days to keep daily and before-restore backups; 0 = always |
| `KeepNamedDays` | 0 | Days to keep named backups; 0 = until someone deletes them |

**Import the maps from Git** (once; maps that are already on the server are skipped):

```
dotnet run --project tools/MythByte.MapTool -- import-maps src/MythByte.Client/Content/Maps
```

It asks for the login of a developer or admin. Add `--api https://localhost:7390/` for the local API.

## Bug reports

A logged-in player can report a bug with Report a bug in the pause menu. The form has a title (80 characters), a description (1000 characters) and a category (Gameplay, Graphics, Controls, Connection, Other). The client adds its version, the map, the position and a screenshot of the world without the menu (960 x 540 JPEG). The API adds the username of the logged-in account. The form says that these details are sent along.

| Endpoint | Access | What it does |
|---|---|---|
| `POST /api/bug-reports` | `Permissions.Player` | Validates the report and saves it in the Discord outbox |

- The Discord bot posts the report in the bug-reports forum with the tag Open. The forum is set in the bot options: `DISCORD_BUG_REPORT_ENABLED` and `DISCORD_BUG_REPORT_CHANNEL_ID` on the server (see Bot on the server). The forum needs a tag named `Open`. While this channel is off, the bot skips reports and does not post them later.
- One report per account per 5 minutes (`BugReports:MinutesBetweenReports`); sooner gives 429. Invalid reports and reports that could not be saved do not count. The limit is kept in memory, so it is empty after a restart of the API.
- The Discord post shows the username of the account that sent the report, also when the profile is private, so the team can ask questions. It never contains the email address or account id. The API log has the account id and the title of every report.
- A request can be at most 1000 KB, so it fits within the nginx default of 1 MB. The screenshot can be at most 700 KB; the client leaves it out when it is bigger.

## Client

`dotnet run --project src/MythByte.Client` opens the game window. It renders at 1920 x 1080 and scales to any window size with black bars (pixel art stays sharp). Settings live in `src/MythByte.Client/appsettings.json` (`Client` section: window size, fullscreen, target FPS, language, start map, `ApiBaseUrl`, `ApiTimeoutSeconds`, `GameServerHost`, `GameServerPort`, `ConnectTimeoutSeconds` and `DisconnectTimeoutMilliseconds`). The released client uses `https://api.mythbyte.nl/` and `play.mythbyte.nl`; `dotnet run` and Visual Studio start it in Development, where `appsettings.Development.json` (not published) points it at `https://localhost:7390/` and the game server on `127.0.0.1`.

| Action | Keyboard | Gamepad (Xbox / PlayStation) |
|---|---|---|
| Move / navigate | Arrows or WASD | D-pad or left stick |
| Confirm | Z or Enter | A / Cross |
| Back / menu | X or Escape | B / Circle, or Start |
| On-screen keyboard: delete | - | X / Square |
| On-screen keyboard: upper/lower case | - | Y / Triangle |

Every screen works with a gamepad only. The button prompts follow the device that was used last (`IInputService.ActiveDevice`): keys after a key press, gamepad buttons after a button press or stick push, and keys again when the gamepad disconnects. The controller type is detected when a gamepad connects (`ControllerDetection`, by Sony's vendor id or the controller name): PlayStation controllers show cross, circle, square and triangle, all others show the Xbox letters A, B, X and Y. Screens draw their prompts through `IButtonPrompts`. Choosing a text field with A opens an on-screen keyboard with every character that is allowed in emails and passwords; Done goes to the next field, B closes it, and typing on a real keyboard closes it too.

Screens: title (shows the version), log in, create account, connecting, update needed, world and a pause menu (Resume, Report a bug, Title Screen, Quit; Report a bug only when logged in). Enter (or A) on the title opens the log in screen (username or email and password); "Create account" opens the register screen (username, email, password, repeat password). In these screens Tab or the arrow keys move between fields and buttons, Enter chooses and Escape goes back. The client checks the same rules as the API before sending and shows the API's message when something fails; after logging in or registering the client connects to the game server and the world opens. When the server rejects the client as outdated, the update screen opens instead and offers to start the launcher. When the game server is offline or full, the world still opens for now (until US12). The token is kept in memory only (`IAuthSession`) and all API calls go through `IApiClient`, which always returns an `ApiResponse`. The world screen loads the Tiled map `Content/Maps/start.tmj`, a small test village (36 x 24 tiles) with houses, a pond and tall grass; the camera follows a placeholder player marker that moves one tile per key press and is blocked by the collision layer.

Maps are made in the map editor (below) and stored on the server. Until they are published from there (US186), the game reads the maps in `src/MythByte.Client/Content/Maps`, which can be edited in [Tiled](https://www.mapeditor.org/) (tilesets in `Content/Tilesets`, grouped in subfolders per area and theme, for example `Tilesets/Outdoor/Snow`). Maps are saved as Tiled JSON (`.tmj`, tilesets `.tsj`). The game server copies the same `.tmj` and `.tsj` files to its output. Tiles bigger than the 64 x 64 grid (trees, logs) are drawn at full size, anchored at the bottom-left of their cell like in Tiled.

Maps remember the `name` of every tile they use (map property `tileNames:<tileset>`), so reordering a tileset does not break them. The map editor does this by itself. After saving a map in Tiled, run `dotnet run --project tools/MythByte.MapTool -- sync-names src/MythByte.Client/Content/Maps`; add `--rewrite-ids` after a tileset was reordered to store the new tile ids.

## Launcher

`MythByte.Launcher` keeps the client up to date.

- **Windows:** download [`MythByte-Setup.exe`](https://github.com/MythByteDevelopment/MythByte/releases/latest/download/MythByte-Setup.exe) and run it (this link always gives the newest one). It installs the launcher for the current user, without administrator rights, and adds MythByte to the Start menu; a desktop shortcut is optional. Search for MythByte to start it. Windows can warn about an unknown publisher, because the installer is not signed: choose More info, Run anyway.
- **Linux:** download `MythByte-Launcher-<version>-linux-x64.tar.gz` from the latest release, unpack it and start `MythByte.Launcher`.

1. It asks GitHub for the latest release that is not a pre-release (public API, no token) and shows the installed and the new version.
2. It downloads the client package for the platform with progress and checks it against its `.sha256`. A damaged package is never installed.
3. It swaps the client folder and starts the game. When the new version stops with an error within 4 seconds, the previous version is put back.

- Cancel keeps the installed version and starts it. Without internet, or while a release has no packages yet, the installed version starts too.
- When something fails the launcher shows why, with Try again, Play (the installed version) and Quit. It works with keyboard, mouse and gamepad.
- The client is installed in `%LOCALAPPDATA%\MythByte\client` (Windows) or `~/.local/share/MythByte/client` (Linux). An update that was interrupted is repaired on the next start.
- The launcher saves its own location in `launcher-path.txt` next to the client folder, so the client can start it from the update screen. A client that was unpacked by hand shows where to download the launcher.
- The launcher does not update itself; run the newest `MythByte-Setup.exe` (or unpack the newest package on Linux) when a release needs a newer one. The installed game is kept. Launchers from before the installer (US193) cannot install newer clients, so replace those once.
- Uninstall MythByte in the Windows settings under Installed apps. That removes the launcher, the shortcuts and the game; changes that were not sent yet and stamps of the map editor stay.

Settings live in `src/MythByte.Launcher/launcher.json` (`Launcher` section): `WindowWidth`, `WindowHeight`, `ApiBaseUrl`, `Repository`, `InstallDirectory` (empty = the folder above), `RequestTimeoutSeconds`, `StallTimeoutSeconds`, `StartCheckSeconds` and `ClientExitTimeoutSeconds`.

## Map editor

**Download:** get `MythByte-MapEditor-<version>-win-x64.zip` (or `-linux-x64.tar.gz`) from the [latest release](https://github.com/MythByteDevelopment/MythByte/releases/latest), unpack it in a folder of your own (not Program Files) and start `MythByte.MapEditor`. It needs no .NET and no Git: the tilesets, sprites and shared stamps of that release are inside. Windows can warn about an unknown publisher the first time, because the program is not signed.

**Updates:** on start it looks for a newer release and shows an Update button on the login screen. It downloads the package, checks its `.sha256`, replaces its own folder and restarts. The previous version stays next to it as `<folder>.old` until the next update; files you added or settings you changed in the folder are in there. A pre-release is never offered.

**From the code:** `dotnet run --project tools/MythByte.MapEditor`. It then uses the tilesets, sprites and stamps in your Git folder and never updates itself.

It starts with a login screen: nothing can be seen or done before you log in with a MythByte account that has the role Developer or Admin. It edits the maps on the server (see World storage).

It uses the live server. For the local API:

```
dotnet run --project tools/MythByte.MapEditor -- --MapEditor:ApiBaseUrl=https://localhost:7390/
```

- **Look:** it is a development tool, so it uses a normal font (Roboto), icons and a neutral dark theme (`Theme`, `EditorFont`) instead of the game's pixel style. The fonts and their license are in `tools/MythByte.MapEditor/Fonts`.
- **Layout:** like RPG Maker: menu bar and icon toolbar on top, tile palette with tileset tabs on the left, the Maps, Tilesets and Stamps lists below it and the map on the right. Hover an icon to see its name and shortcut in the status bar.
- **Maps:** click a map in the Maps list to open it. `caves/mine` as name makes a folder. The File menu has New, Open, Save as copy, Rename, Delete and Deleted maps (to bring one back). There is no Save: a new map is on the server at once and every change is sent and saved by itself. The logged-in account is shown at the top right; File, Log out goes back to the login screen.
- **Together:** everyone who has the map open sees each other's changes right away, also during a stroke. A list at the top right of the map shows who is there, with their colour and layer (View, People hides it); their cursors are on the map. The last edit on a tile or object wins. Undo and redo only change your own edits and leave what someone else changed after you.
- **Backups:** File, Backups lists the backups of all maps. Make one with a name, or click one to look at a map without changing anything, restore one map or everything, download it as `.zip` (to your Downloads folder) or delete it. See World storage, Backups.
- **No connection:** the menu bar shows `Connecting` and how many changes are waiting instead of `Live`. Keep working: the editor connects again by itself and sends them. They are also kept in `%LOCALAPPDATA%\MythByte\map-editor\drafts` (Linux: `~/.local/share/MythByte/map-editor/drafts`). If you close the editor before they are sent, it asks to send or discard them when you open the map again. When the login expires the login screen opens; after logging in your map is still open.
- **Palette:** every tileset in `Content/Tilesets` as a folder tree (Tilesets list), tabs for the tilesets in the same folder, tiles labelled with their `name`. A tileset is added to the map when it is first used; every tileset needs its own name. A new PNG without a `.tsj` gets one on start or Reload: 64 x 64 tiles, or the size at the end of the file name (`trees_64x128.png`), named `<file>_000`, `<file>_001` and so on. Rename those before using them in maps.
- **Painting:** pencil, rectangle, flood fill, eraser and pick on Ground, Decoration, Collision and Encounter. Collision and Encounter use the tiles in `Tilesets/Markers` and are shown as overlays. Start position sets the spawn point (`spawnX`/`spawnY`).
- **Stamps:** drag over tiles in the palette, or over the map with the right mouse button, to place them as one stamp. Saved stamps are stored per tileset in `tools/MythByte.MapEditor/Stamps`; commit them to share them. In the downloaded version your own stamps are stored in `%LOCALAPPDATA%\MythByte\map-editor\stamps` (only for you), next to the shared ones from the release.
- **Objects:** in object mode, double-click the map to place an object or edit one, drag to move it: `npc`, `door`, `transition`, `sign`, `healing_center`, `shop`, `spawn` and `sprite` (PNGs from `Content/Sprites`), saved in the `Objects` layer with their properties (`MapObjectTypes` in Shared). The game does not use them yet.
- **Changed tilesets:** tiles are linked by `name`, so reordered or grown tilesets are remapped on open. Tiles whose name no longer exists are marked with a red `?` and listed under Edit, Missing tiles; they are kept until they are painted over or the name returns. The game refuses such a map.
- **Older tilesets:** a map remembers how many tiles each tileset had (map property `tileCount:<tileset>`). When yours has fewer, the editor warns that your tilesets are older than the map: update the map editor, or pull the latest version from Git and press F5. A map with a tileset that you do not have at all is not opened.

| Control | Action |
|---|---|
| Left mouse / right mouse | Use the tool / pick a tile or drag to copy an area |
| Wheel, Shift + wheel, middle mouse, Space + left mouse, arrow keys | Scroll the map |
| Ctrl + wheel | Zoom (25% to 300%) |
| M, O, P | Map mode, object mode, start position |
| B, R, F, E, I | Pencil, Rectangle, Flood fill, Eraser, Pick |
| 1, 2, 3, 4 | Ground, Decoration, Collision, Encounter |
| G, C, V | Show or hide grid, collision, encounter |
| Double-click or Enter / Delete | Edit / delete the selected object |
| Ctrl + Z / Ctrl + Y | Undo / redo |
| Ctrl + N / Ctrl + O | New / open |
| F5 | Reload tilesets, sprites, the map list and the map |

Settings live in `tools/MythByte.MapEditor/mapeditor.json` (window size, content and stamps folders, `ApiBaseUrl`, `ApiTimeoutSeconds`, `DraftsDirectory` (empty = the folder above), `DownloadsDirectory` (empty = your Downloads folder), `ReleasesUrl`, `Repository`, undo steps).

## Team and access

Access is given through GitHub teams in the MythByteDevelopment organization; they mirror the Discord roles.

| Team | Repo role | Board | Code owner for |
|---|---|---|---|
| Admins | Admin | Admin | Everything, `.github/`, `deploy/`, `Directory.Build.props` |
| Developers | Write | Write | All code |
| Pixel Artists | Write | Write | `src/MythByte.Client/Content/` |
| Testers | Triage | Write | - |

`main` only changes through pull requests: 1 approval from a code owner (`.github/CODEOWNERS`), the `build-test` check must pass, and force-pushes and deleting `main` are blocked.

Published releases are posted to the Discord releases channel by a GitHub webhook. Only Admins can create repositories in the organization, and merged branches are deleted automatically.

Security: Dependabot opens grouped update PRs for NuGet and GitHub Actions every Monday and security fixes as soon as a vulnerability is known, secret scanning blocks pushes that contain secrets, and CodeQL scans C# and the workflows on every push. Anti-cheat for online play is planned under the `epic: Security` label (US154 to US162); the rules are in section 15 of `MythByteDevelopment.md`.

Pull requests are labelled automatically by the files they change (`code`, `art`, `docs`, `ci`; pull requests from forks are skipped and need labels by hand), and Generate release notes groups them by those labels (`.github/release.yml`). When CI fails on `main` or a release fails, a message is posted in the Discord `mythbyte-github` channel (repository secret `DISCORD_CI_WEBHOOK`).

Issues use the templates in `.github/ISSUE_TEMPLATE` (Bug, User story, Task) and pull requests use `.github/PULL_REQUEST_TEMPLATE.md`. How to contribute is in `CONTRIBUTING.md`.

## License

All rights reserved: the code and art are public to read, not to reuse. See `LICENSE`.


## Game server

`dotnet run --project src/MythByte.GameServer` starts the headless game server on UDP 7780. Settings live in `src/MythByte.GameServer/appsettings.json` (`GameServer` section: `Port`, `TickRate`, `MaxPlayers`, `DisconnectTimeoutMilliseconds`, `MaxPacketsPerSecond`, `ThrottledSecondsBeforeKick`; override with environment variables like `GameServer__MaxPlayers`).

Clients connect with their protocol and app version. Another version is rejected with "Update your client to vX.Y.Z.", and a full server refuses new players. Game packets are typed contracts in Shared, limited to 2048 bytes and validated before any handler runs; a client that floods the server is throttled and then kicked. The handshake, packet format and every packet are documented in `NETWORKING_README.md`.

### Battle rules

Turn order, skill effects, catch chance and run chance are pure rules in `src/MythByte.Rules/Battles` (`BattleRules`, `CatchRules`). The catch and run factors are in the `GameRules` section of the game server's `appsettings.json`. Every formula, with examples, is in `BATTLE_README.md`. The game does not use the rules yet; that comes with wild battles (US30).

## Discord bot

The MythByte bot (`tools/MythByte.DiscordBot`) posts game news, bug reports and alerts in Discord. The API and the game server never call Discord: they write a message to the `DiscordOutbox` table through `IDiscordOutbox` (Application), and the bot reads the table every 5 seconds and posts what is due.

```csharp
await outbox.AddAsync(new DiscordMessage
{
    Type = DiscordMessageType.RareSpawn,
    Title = "A rare companion appeared",
    Text = "{player} found it in the forest.",
    Player = new DiscordPlayer(name, isProfilePublic)
});
```

- **Types:** `BugReport`, `ServerAlert`, `RareSpawn`, `WorldBoss`, `GameEvent`, `TournamentResult` and `Release`. The channel key is the type name unless the writer sets another `ChannelKey`.
- **Posts:** embeds with fields and an optional PNG or JPEG image (at most 8 MB). In a channel with `IsForum` on, a message becomes a forum post with its tags; tags are matched by name, and unknown tags are logged and left out.
- **Player names:** write `{player}` and pass `Player`. A private profile is saved as "A player", so the name never reaches the table. Never put a name in the text directly. Bug reports are the exception: they always show the username (see Bug reports).
- **Status:** `Pending`, `Sent`, `Skipped` (its channel is off or not in the options; it is not posted later) or `Failed`.
- **Retries:** 10 seconds after the first failure, doubling up to 1 hour. After 20 attempts (about 12 hours) the message is `Failed` and logged as an error. When Discord is down the bot stops that round, so other messages keep waiting.
- **No double posts:** before every retry the bot looks for the message's reference (`MythByte #1a2b3c4d`, in the embed footer) among the last 100 messages or the active forum posts.
- **Rate limit:** at most 20 posts per minute per Discord channel; the rest waits. A rate limit from Discord itself pauses that channel and does not use an attempt.

Settings are in the `DiscordBot` section of `tools/MythByte.DiscordBot/appsettings.json`: `PollSeconds`, `PostsPerMinute`, `MaxAttempts`, `FirstRetrySeconds`, `MaxRetrySeconds`, `RequestTimeoutSeconds` and per channel key `Channels:<key>:Enabled`, `ChannelId` and `IsForum`. The bot does not start when an enabled channel has no valid id.

### Create the Discord bot

1. On https://discord.com/developers/applications choose New Application, then Bot, Reset Token and copy the token.
2. Under OAuth2, URL Generator, tick `bot` and the permissions View Channels, Send Messages, Create Posts, Send Messages in Threads, Embed Links, Attach Files and Read Message History. Open the link and add the bot to the server. It also needs these permissions in private channels.
3. In Discord turn on Settings, Advanced, Developer Mode. Right-click the server and the channels and choose Copy ID.

Run it locally (start the API once first, it creates the table):

```
dotnet user-secrets set "DiscordBot:Token" "<token>" --project tools/MythByte.DiscordBot
dotnet user-secrets set "DiscordBot:GuildId" "<server id>" --project tools/MythByte.DiscordBot
dotnet user-secrets set "DiscordBot:Channels:RareSpawn:Enabled" "true" --project tools/MythByte.DiscordBot
dotnet user-secrets set "DiscordBot:Channels:RareSpawn:ChannelId" "<channel id>" --project tools/MythByte.DiscordBot
dotnet run --project tools/MythByte.DiscordBot
```

### Bot on the server

The bot is the `discordbot` service in `deploy/docker-compose.yml`, in the profile `discord`, so the rest of the stack also runs without it. In `/opt/mythbyte/.env` set `COMPOSE_PROFILES=discord`, `DISCORD_BOT_TOKEN`, `DISCORD_GUILD_ID` and per type `DISCORD_<TYPE>_ENABLED=true` with `DISCORD_<TYPE>_CHANNEL_ID` (for example `DISCORD_BUG_REPORT_CHANNEL_ID`). Then run `docker compose up -d` and check `docker compose logs -f discordbot`. The image has the same version as the API and the game server, so it updates together with them.

## Continuous integration

`.github/workflows/ci-build-test.yml` runs on every pull request to `main` (and on pushes to `main`): restore, build (Release, `--no-restore`) and test (`--no-build`) of `MythByte.slnx` on .NET 10. A failing build or test fails the check. `main` is protected so pull requests can only be merged when this check passes. The same job checks the server updater (`bash -n`, shellcheck, `deploy/tests/update-tests.sh` and `deploy/tests/backup-tests.sh`).

The tests run against a real PostgreSQL 18 service container in CI and in the release workflow; no secret is needed. The tests in `PostgreSqlDatabaseTests` create a throwaway database, migrate it (directly and through API startup) and drop it again. They read the server from `MYTHBYTE_TEST_POSTGRESQL` and are skipped when it is not set, so locally you can run them against the development database:

```
$env:MYTHBYTE_TEST_POSTGRESQL = "Host=127.0.0.1;Port=5432;Username=postgres"
dotnet test
```

## Releases and automatic updates

### Making a release

Publishing a GitHub release with a tag like `v1.2.3` (or `v1.2.3-beta.1` as pre-release) runs `.github/workflows/release.yml`:

1. Validates the tag and takes the version from it (`v1.2.3` becomes `1.2.3`).
2. Restores, builds and tests the solution with that version, including the PostgreSQL tests. Failing tests stop the release.
3. Waits for an Admin to approve the `release` environment (Actions run > Review deployments) before anything is published.
4. Builds and pushes the Docker images `ghcr.io/mythbytedevelopment/mythbyte-api`, `mythbyte-gameserver` and `mythbyte-discordbot` with the version tag, plus `latest` for non-pre-releases.
5. Publishes the client (`MythByte-<version>-...`) and the map editor (`MythByte-MapEditor-<version>-...`) self-contained for Windows (`win-x64.zip`) and Linux (`linux-x64.tar.gz`), and the launcher for Linux (`MythByte-Launcher-<version>-linux-x64.tar.gz`), with `.sha256` files and attaches them to the release.
6. Builds `MythByte-Setup.exe` with the Windows launcher on a Windows runner, installs, updates and uninstalls it as a test, and attaches it with its `.sha256`.

A package has one program file with its folders (`Content`, `Languages`), its settings file, the SDL2 and OpenAL libraries and `version.txt`, which the launcher and the map editor use to check an update. This is `packaging/Package.targets`, switched on with `-p:PublishPackage=true`:

```
dotnet publish src/MythByte.Client -c Release -r win-x64 -p:PublishPackage=true -p:Version=1.2.3 -o publish/MythByte
```

The installer is an [NSIS](https://nsis.sourceforge.io) script, `packaging/windows/setup.nsi`. Build it on Windows with PowerShell 7 with `./packaging/windows/build-setup.ps1 -Version 1.2.3` (installs NSIS with Chocolatey when it is missing); the result is in `publish`. `test-setup.ps1` installs, updates and uninstalls it and also runs on every pull request. It only runs for a user that does not have MythByte installed.

Version numbers are never edited by hand. `GET /api/system/version` returns the running API version and the client shows its version on the title screen and in the window title.

To release: GitHub > Releases > Draft a new release, tag `vX.Y.Z` on `main`, Publish (or `gh release create vX.Y.Z --generate-notes`).

### Automatic updates on the server

The server installs every new release by itself. `mythbyte-update.timer` runs `/opt/mythbyte/update.sh` every 5 minutes:

1. Asks GitHub for the latest release. Drafts and pre-releases are never installed automatically, and it never goes back to an older version by itself.
2. Downloads the images. While they are not there yet (the release is still building or waiting for approval), it changes nothing and tries again on the next run.
3. Stops the API, game server and Discord bot, and backs up the database with `pg_dump` to `/opt/mythbyte/backups` (`.dump` files, the newest 10 are kept).
4. Sets `APP_VERSION` in `.env`, starts the new version and waits until `/api/system/version` reports it and the game server keeps running.
5. If that fails, it puts the previous version and the database backup back and skips that release from then on. The next release is installed normally.

Players are disconnected during an update. An update that is interrupted, for example by a power loss, is finished on the next run.

| Command (on the server) | What it does |
|---|---|
| `sudo /opt/mythbyte/update.sh` | Check for a new release now (prints nothing when there is none) |
| `sudo /opt/mythbyte/update.sh v1.2.3` | Install this version and stay on it (pin); also for pre-releases |
| `sudo /opt/mythbyte/update.sh latest` | Unpin and follow the latest release again; also retries a release that failed before |
| `journalctl -u mythbyte-update -n 50` | Log of the updater |
| `systemctl list-timers mythbyte-update.timer` | When it runs next |
| `sudo systemctl stop mythbyte-update.timer` / `start` | Pause / resume until the next reboot |
| `cat /opt/mythbyte/state/failed-versions` | Releases that are skipped |

Pinning an older version does not change the database back; only a failed update restores its backup.

Settings are optional, in `/etc/mythbyte/updater.env` (example in `deploy/updater.env.example`): `BACKUPS_TO_KEEP` (10), `HEALTH_TIMEOUT_SECONDS` (300) and `GITHUB_TOKEN` (only needed when the repository is private).

A release only replaces the images. When `docker-compose.yml`, `update.sh` or the systemd files change, copy them to the server once with the commands under Server deployment.

The updater is tested with stubs for `docker` and `curl`, also in CI: `bash deploy/tests/update-tests.sh` (Linux, WSL or a Linux container). `bash deploy/tests/backup-tests.sh` makes a backup in a real PostgreSQL container, restores it and checks the data (needs Docker).

## Server deployment

MythByte runs on the server with Docker Compose from `/opt/mythbyte`. The files are in `deploy/`:

| File | Purpose |
|---|---|
| `deploy/docker-compose.yml` | `db` (PostgreSQL 18, no published port), `api`, `gameserver` and `discordbot` (only with the profile `discord`), all `restart: unless-stopped` |
| `deploy/.env.example` | Every setting and secret; copy it to `/opt/mythbyte/.env` |
| `deploy/update.sh` | Updater: installs new releases with backup and rollback |
| `deploy/systemd/mythbyte-update.service`, `.timer` | Runs the updater every 5 minutes |
| `deploy/updater.env.example` | Optional updater settings for `/etc/mythbyte/updater.env` |
| `deploy/nginx/mythbyte.conf` | Nginx site for `https://api.mythbyte.nl`, sends everything to the API on `127.0.0.1:5390`; requests under `/api/world/` can be 10 MB and can be WebSockets (live map editing) |

The API waits until the database is healthy, creates the database and applies the migrations; the game server starts after the API is healthy. The images come from a published release, so publish one first.

First installation on the server:

```
sudo ss -tulpn | grep -E ':(5390|7780)\b'
sudo mkdir -p /opt/mythbyte && sudo chown $USER: /opt/mythbyte && cd /opt/mythbyte
base=https://raw.githubusercontent.com/MythByteDevelopment/MythByte/main/deploy
curl -fsSL $base/docker-compose.yml -o docker-compose.yml
curl -fsSL $base/.env.example -o .env && chmod 600 .env
nano .env
```

The first command must print nothing (ports free). In `.env`, fill in `DB_PASSWORD` (a long random one; no `;`, `$` or quotes) and `JWT_KEY` (at least 32 characters). PostgreSQL only reads `DB_PASSWORD` on its first start; changing it later does not change the password in the database. While the GHCR packages are private, run `sudo docker login ghcr.io` first with a token that has `read:packages` (with `sudo`, because the updater runs as root).

Install the updater. The first run installs the latest release, and the timer does the rest. Run this block again when the compose, updater or systemd files change:

```
cd /opt/mythbyte && base=https://raw.githubusercontent.com/MythByteDevelopment/MythByte/main/deploy
sudo apt install -y jq curl
curl -fsSL $base/docker-compose.yml -o docker-compose.yml
curl -fsSL $base/update.sh -o update.sh && chmod +x update.sh
sudo curl -fsSL $base/systemd/mythbyte-update.service -o /etc/systemd/system/mythbyte-update.service
sudo curl -fsSL $base/systemd/mythbyte-update.timer -o /etc/systemd/system/mythbyte-update.timer
sudo ./update.sh
sudo systemctl daemon-reload && sudo systemctl enable --now mythbyte-update.timer
docker compose ps
```

Then nginx:

```
sudo curl -fsSL $base/nginx/mythbyte.conf -o /etc/nginx/sites-available/mythbyte
sudo ln -sf /etc/nginx/sites-available/mythbyte /etc/nginx/sites-enabled/mythbyte
sudo nginx -t && sudo systemctl reload nginx
sudo certbot --nginx -d api.mythbyte.nl --redirect
curl https://api.mythbyte.nl/api/system/version
```

Certbot adds the HTTPS settings to `/etc/nginx/sites-available/mythbyte`; run it again after replacing that file.

DNS for `mythbyte.nl`: A records for `mythbyte.nl` and `*.mythbyte.nl` point to the server. `api.mythbyte.nl` is the API, `play.mythbyte.nl` is the game server (UDP 7780) and `mythbyte.nl` is reserved for the website (US101).

Forward UDP 7780 to the server in the KPN modem (`http://192.168.2.254`, port forwarding: protocol UDP, external and internal port 7780). The API needs no forward of its own; it uses the existing HTTPS port 443. Docker-published ports bypass ufw, so only the ports in the compose file are reachable.

Another host port: change `API_PORT` (and the port in `mythbyte.conf`) or `GAMESERVER_PORT` (and the modem forward) in `.env`. Logs: `docker compose logs -f api gameserver`.

### Switching a server from SQL Server to PostgreSQL

Once, for a server that still runs a version with SQL Server. PostgreSQL starts empty: accounts are not moved, so everyone registers again.

1. Stop the update timer before the first release with PostgreSQL is published, so the old updater does not try to install it. If an update is running, wait until it is done.

   ```
   sudo systemctl disable --now mythbyte-update.timer
   systemctl status mythbyte-update.service
   ```

2. Merge to `main`, publish the release and wait until its images are published.

3. Stop MythByte, make a last SQL Server backup and remove the old containers. Only continue when the backup file is there.

   ```
   cd /opt/mythbyte
   docker compose stop $(docker compose config --services | grep -vx db)
   docker compose exec -T db bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -Q "$0"' "BACKUP DATABASE [MythByte] TO DISK = N'/var/opt/mssql/backups/MythByte-last-sql-server.bak' WITH INIT, CHECKSUM"
   sudo ls -lh backups/MythByte-last-sql-server.bak
   docker compose down
   ```

4. Install the new Compose file and updater. `.env` keeps `DB_PASSWORD`; the version is reset so a failed start never goes back to a version that needs SQL Server.

   ```
   base=https://raw.githubusercontent.com/MythByteDevelopment/MythByte/main/deploy
   curl -fsSL $base/docker-compose.yml -o docker-compose.yml
   curl -fsSL $base/update.sh -o update.sh && chmod +x update.sh
   sed -i -e 's/^APP_VERSION=.*/APP_VERSION=latest/' -e '/^DB_EDITION=/d' -e '/^DB_MEMORY_LIMIT_MB=/d' .env
   sudo chown root: backups
   ```

5. Start the new version, check it and turn the timer on again.

   ```
   sudo ./update.sh latest
   docker compose ps
   curl https://api.mythbyte.nl/api/system/version
   sudo systemctl enable --now mythbyte-update.timer
   ```

6. Register again, give the first admin the role (see Accounts and login) and import the maps (see World storage).

The old data stays in the volume `mythbyte_mythbyte-db`, and the updater never removes the `.bak` files. When everything works: `docker volume rm mythbyte_mythbyte-db`.

The image stays on PostgreSQL 18: a newer major version cannot read the old data files, so that needs a backup and restore.

## Ports

| Service | Port |
|---|---|
| API (development) | https 7390, http 5390 |
| API (server) | 127.0.0.1:5390, public through nginx at `https://api.mythbyte.nl` (443) |
| Game server | UDP 7780 (`play.mythbyte.nl`), forwarded in the KPN modem |
| PostgreSQL (server) | not published, only inside the Compose network |
| PostgreSQL (development) | Docker on 127.0.0.1:5432 |

## Claude skill

`.claude/skills/mythbyte/SKILL.md` describes the coding conventions, architecture and art style (sober medieval, 64 x 64 sprites) for this repo, matching `MythByteDevelopment.md`.
