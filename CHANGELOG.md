# Changelog

## 0.2.3 — experimental build, initial validation complete

- Changed the default `RegrowHours` from 1 to 168 in-game hours (seven days). Existing configuration values are preserved; set 168 manually when upgrading from the test configuration.
- Updated the plugin version and startup banner to 0.2.3. No other gameplay logic or migration behavior changed.
- Translated the project TODO and installation guide into English; the build script now uses Y/N for its installation prompt. Preserved historical test results and outstanding tasks.
- Owner compiled the DLL; assembly and 168-hour default verified. Startup, town protection, colliderless tree cutting and yield of 20 verified in LogOutput(2).log. Actual regrowth and remaining tests are pending. The verified DLL is available in [dist/v0.2.3](dist/v0.2.3); a formal GitHub pre-release remains pending.

## 0.2.2 — development/testing

- Added the town-oriented cutting restriction text.
- Implemented discreet regrowth with a configurable player-distance threshold, off-screen condition and persistent pending regrowth.
- Added native axe conversion of verified lumber, logs and empty salt barrels to configurable quantities of firewood.
- Preserved the existing tree output and crate distribution behavior.
- Confirmed nine of fifteen primary in-game tests, with additional confirmation that cargo-derived firewood can be consumed in a stove and the original lumber disappears. Logs prefab 205 was identified; its cutting test is still pending.
- Known open issues and full test status are recorded in the TO DO.

## 0.2.1 — tested

- Set the default tree yield to 20 pieces.
- Supported distribution across multiple partially occupied nearby crates, leaving excess firewood on the ground.
- Introduced in-game-hour regrowth timing and persistent cut-tree state.
- All nine primary tests confirmed by the project owner.

## 0.2.0 — earlier development

- Added contextual axe-action hints, persistent trees, urban cutting restriction and automatic storage in eligible empty crates.
- Continued support for colliderless tree targeting.

See [TODO.md](TODO.md) for the detailed historical testing and decisions.
