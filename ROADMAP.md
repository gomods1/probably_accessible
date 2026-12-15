# Roadmap

Ticked only when verified in the running game.

## M1 Foundation
- [x] BepInEx + Harmony loader, Prism speech, logs, DEV/Release builds
- [x] Input gate (claimed keys hidden from the game), one key grammar
- [x] Localization table loader following the game's language

## M2 Menus
- [x] Main menu, new game (scenario, perks, difficulty), load game
- [x] Pause menu
- [x] Options, with the mod's settings section
- [x] Main-menu options (same reader as the in-game options)
- [ ] Generic confirmations checked on every path that raises one

## M3 The store
- [x] Store objects, HUD keys, state and cash events
- [x] Items: summary (price and worth at the counter), details, item menu, quick moves, drag and drop, sort
- [x] Customers: arrival with portrait description, dialogue, choices, leaving
- [x] Negotiation: selling and buying, wholesale, "you paid"
- [x] Bargain panel (verified day 12: odds, rules, a failed demand)
- [ ] Barter (verified; merged rows re-test), information dealer (verified), gun orders, appraisal, procurement
- [ ] Feature pointing (negotiation tools / notebook elements on item features): built; Point out from the tablet not yet exercised
- [x] Fixtures section (built; verify each fixture's menu)
- [ ] Security: report button (verified: state, confirm), shooting (verified), inspection with seizure (verified), arrest, contraband fines (built, not reached)
- [x] Wanted criminals: posters described from the poster art (sepia, head and collar), customers from the counter art; a wanted visit (Arthur Lafleur) confirmed the match is possible

## M4 Day cycle
- [x] End of day, sleep, nightly report, calendar, status
- [x] Going out: choice window, transit map, dumping ground
- [ ] Commissary (verified), Dr Jackson night location, upgrade merchant, other locations
- [ ] Rent day (paying and not paying verified), loan shark and mortgage (verified), game over (bombed, verified), other endings

## M5 Other panels and machines
- [ ] PC marketplace / requests, Wild network, labeler, exchange, loan panel, water scanner, chem finisher,
      multi-page documents, newspaper, notebook, security record
- [x] Late-game machine panels: chem finisher recipes, intake/outlet hoppers, storage coordinator, reactor upgrades,
      mind reprogrammer, programmable printer chip (opened and used with DEV gives)
- [x] Phone: dialing a contact's number, the call's lines and answers (Joe Wild 8376 opens Wild's Network)

## M6 Help, languages, docs
- [x] F1 help per screen
- [x] Mouse wording rewritten in tooltips ("Double-Click To Open") and window texts (storage coordinator prompts)
- [x] Lang files for every language the game ships complete: zh, fr, de, ja, pl, ru, es (it, ko, pt-BR are stubs in the game; English fallback)
- [x] README for players (session 5; check it again before the release)

## M7 Proof
- [ ] Full sighted pass to the end of the game
- [ ] Blindfold pass
- [ ] Agent reviews for uncovered content, fixes (reviews done: docs/review_final_*.md; fixes built, part verified)
