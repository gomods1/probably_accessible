# Playtest log and coverage map

Status values: verified (exercised in the running game with the speech log matching the screenshot), partial
(reached, gaps listed), built (code exists, not yet exercised), missing.

## Coverage map

| Screen / mode | Status | Notes |
|---|---|---|
| Main menu | verified | waits for the scene-load fade; its picture is described in a section of its own |
| First start: welcome panel | verified | with no settings file: title and text spoken on opening, then the data choice, the privacy policy link, Discord, Close |
| Beta branch notice | verified | with a temporary beta.txt beside the exe |
| Mods page | verified | empty, and with three test mods: facts, activate, approval question, refusal, deactivate, load order, search, auto-sort. Not seen: "Review and enable", Workshop mods (their page link, unsubscribe, upload date and rating lines) |
| A mod's settings window | verified | DEV `modcfg <mod id>`: checkbox, slider, choice, text, Apply with the restart note, defaults |
| Credits | verified | a section per heading, one line per role |
| Load game with no saves | verified | says so on opening |
| New game: scenario, perks, difficulty | verified | defaults focused |
| New game: House Rules (custom difficulty) | verified | 84 stops: "Retail markup (%), edit field, 15", then its slider; row labels are not stops of their own; Ctrl+Up on either gives the setting's info text ("The weekly rent at the start of the run...") |
| Load game (saves, earlier days, duplicate, delete) | verified | load, earlier day listing; duplicate/delete not pressed |
| Store: sections, HUD keys M/T/C | verified | |
| Store objects (shutter, bell, tablet, dismiss, report, transfer, magnifier, phone, recorder, calendar, credit display, clientele, reputation, poster, door, sleeping bag) | verified | report button not pressed with a customer |
| Store state events (open/closed) | verified | session 2 |
| Customer arrival with portrait description, leaving | partial | 212 portraits described; session 4: `look_lou_sec` was wrong (Lou called "a young man"), fixed; the others not re-checked against the art (STATUS next step 2) |
| Dialogue lines and choices (counter) | verified | |
| Tutorial hints and control-hints overlay | verified | keys instead of mouse text, heard 2026-12-15: English up to the first sale, plus both bargain hints and the night services hint (shown with DEV `hint`); the opening hints in es, de, fr, pl, ru, ja, zh. Not heard: the hints for the display case, closing the store and sleeping |
| Paper notes (read), wanted list | verified | wanted list: names, rewards, each poster described from the poster art (greys, head and collar) in the same words as the counter text, plus the mouth; heard again 2026-12-18 |
| Item menu, quick moves, holding/drop, sort | verified | one-list menu, S, Delete, P, 1-9 and part of a stack (13 of 20) heard 2026-12-15. Drop into a pocket outside heard 2026-12-16 ("Metal Screws moved to Pocket 2") |
| Exact positions (item menu, and while holding) | verified | 2026-12-16: see STATUS.md. Not heard: the heat of an item with three sides on the Repackager (a burglar took it), what the eel tank and the reactor do overnight to their neighbours, room for fish to grow |
| Several quick moves in a row while trading | verified | 2026-12-16: Ctrl+Enter, Ctrl+Shift+Enter, the item menu and Transfer, with a buyer and a seller |
| Negotiation tablet: Selling (wholesale), Buying | verified | rows show "you paid"; offer line with tip |
| Bargain panel | verified | session 3, day 12: every button with its odds ("Demand Discount -10%, 80 percent chance accepted"), details with accept/refuse, the rule ("Always fails on non-criminal customers") and the reputation multiplier; a failed demand: rep toast, customer leaves |
| Barter / information dealer / gun order modes | verified | barter (offers n/m with Left/Right; repeated rows merged: "Wire, 4 of them") and information dealer (offer, Purchase Info, tip, Intel Slip) verified session 3; session 4: gun orders (DEV `next CreateLLGunBuyer`), both kinds: the customer's own gun ("Accuracy > 19 (12, not met)", bonus rows with credits, reward, Accept unavailable) and paid in goods (no gun yet: rows without values, "Paid in goods: 115% of the reward", stock pages); the melee follow-up turns the tablet into Buying; Lou's gift (a free reward choice): the mode change is announced, page turns say the offer, "Received: Backpack (Small), now in Inventory." |
| End of day (services) | verified | |
| Morning calendar: calendar, nightly report, status tabs | verified | attractiveness marks; session 3: loan shark notice, mortgage days |
| Clientele board | verified | |
| Reputation board | verified | perks per faction |
| Recorder | verified | conversations separated, opens on the latest; empty day says so |
| Telephone: dial, status events | verified | no reachable contact yet; phone conversation untested |
| Response windows (choices: going out, crate scan) | verified | going-out choice |
| Transit map | verified | three destinations; event title colour and details (session 3) |
| Dumping ground: ground, pockets, backpack, scavenging | verified | finds announced, Ctrl+Enter to a pocket, move menu; session 3: counters after each search, satchel in the backpack slot, return home announced; session 4: panel named "Scavenge", the backpack itself is the first item of its section (taken off to the ground, "Backpack (Small) moved to Backpack slot.") |
| Commissary (night location) | verified | session 3: panel named, Return; trading inside verified earlier with DEV `commissary` |
| Pause menu | verified | corner Discord duplicate skipped |
| Options (game) + mod settings section | verified | sections, sliders, key capture |
| Fixtures (dossier, trash can, drain, faucet, cassette player, vending machine) | partial | cassette player verified; the faucet was listed before the tap upgrade although the game hides it (fixed, verified after Gutterflow On Tap); vending machine bought (Wild 1200): window read, knife moved in (the move used to target its battery slot: fixed, verified) |
| PC / marketplace requests | verified | unlocked via Wild (DEV favor); new requests announced; object says "new request, 2 requests"; requests read with what you have, reward, days left |
| Wild's network | verified | DEV `wild`; choose, unlock with favor |
| Counterfeit inspection tray | verified | parts described neutrally (lettering spelled, colours, seal, logo); one-of checkboxes; Confront says the issue; result + final price spoken |
| Hemingway guide, colour card | verified | example pictures described in the tray's words, joined to their captions |
| Scratcher ticket | verified | panels scratched one by one, symbols described, "No prize" |
| Flagged goods section | verified | contraband listed with level and place (DEV give pheromone_perfume) |
| Report button | verified | "ready to report this customer"; first Enter asks for confirmation |
| Shooting mode | verified | DEV `shotgun`; raise needs a second Enter; target look; Fire confirm; collapse, lowered, security dialogue and reputation toasts |
| Game over screen | verified | DEV `gameover rent` (screen only): reason, description, picture description, Continue |
| Run summary | verified | dedicated reader: header, tabs with selected state, figures joined to labels, charts as numbers per day, factions with status and score, Main Menu |
| Labeler | verified | DEV give: label choice n of m, Left/Right relabel with new label spoken, details list original label and choices |
| AquaScan, chem scanner, water strip | verified | AquaScan: blank screen said once. Session 4: Composition Spectrometer (chem scanner) on a filled pitcher: "TESTED: 50.00%, Gutterflow", label, each liquid, total; water strip: "Used Water Testing Strip on Water Pitcher.", tested, labeled, "Purity: 50.00%" (the strip's colour repeats the tested name) |
| Commissary | verified | DEV `commissary`: products with tokens, stock, affordability; redeem stamps |
| Exchange directive | verified | DEV give exchange_directive: permanent and promotional exchanges as sentences |
| Rent day: Landlord, pay rent | verified | day 7: answers read, payment and next rent spoken; refused on day 14 (grace) |
| Mortgage payment (loan shark) | verified | session 4, day 21: report note "930 Credits in mortgage payment is due today!"; answers Make payment (930) / Pay off the whole loan (11160), unavailable / Don't pay; paid: "Minus 930 credits"; refused: the Repossession ending |
| Customer's counter not saved (warning) | verified | warning at closing; reload confirmed loss |
| Business cards (phone number drawn in the picture) | verified | Joe Wild: "Phone number: 8 3 7 6" after the card's words |
| Speech bubble colour on arrival and C | verified | Mentor: "Plum grey speech bubble" matches the screen (m084) |
| Augmented Identification Guide | verified | texts read; example picture described (built after the read) |
| Close store with customers waiting | verified | "Close Shutter Confirmation... Are you sure you want to close the Store?" |
| Phone call to a contact (Joe Wild 8376) | verified | digits echoed, "Calling", "Call In Progress", assistant's lines, answers "Browse Wild's Service" / "End Call" open Wild's Network |
| Makeshift reactor upgrades | verified | "Integrity II, level 0 of 5, locked until Integrity I is fully upgraded"; Ctrl+Up: effect, unlock rule, what it unlocks |
| Programmable printer chip | verified (empty) | "Recipes in Memory: 0", Scan All Owned Chips; recipe rows not seen (no scanned chips) |
| Storage coordinator | verified | create preset; preset rows (name field, add, hotkey, delete); add list adds "Cassette Player, in this preset"; hotkey capture passes keys to the game (M bound, no money readout); prompt reworded "Escape cancels" |
| Intake hopper | verified | colour choice, sliders named by caption, radio filter modes (Enter), Add items list, chips "Remove X" (a note's chip says "Title": the game's own label) |
| Mind reprogrammer | verified | "Vigilant, positive perk, cost 2, Add, unavailable"; Ctrl+Up: effect, cost, "Charge: 0" |
| Chem finisher recipes | verified | recipe rows with volume and wet rule; Enter selects ("selected"), machine shows the target |
| Liquid colour in clear bottles | verified | water "looks teal"; water with organic waste "looks brown", as drawn |
| Augmented Identification Guide picture | verified | described after the title, labels in the game's words |
| Item pictures ("Looks: ...") | verified | 704 pictures, 8 languages; a sample heard in the game, Peat in all 8. The rest were checked against the pictures, not heard one by one. A picture without words logs "No words for item picture" |
| Scratch ticket | verified | both sides, covered and scratched panels, result line (2026-12-15); a winning ticket was not scratched in this pass |
| Window texts with mouse wording | verified | trading note in all 8 languages and both hoppers in English heard 2026-12-15; display case and inspection notes not heard. Before: coordinator: "No presets yet. Use Create new preset to start." |
| Calendar bar colours and spans | verified | day 12: two red bars (starts); day 14: "Rent Due, grey bar (this day only)", as drawn (m099) |
| Newspaper | verified | DEV give: articles, price effects in details |
| Multi-page guides | verified | Ribwich guide: page n of m, Left/Right turn, example picture described |
| Food stamp handbook | verified | pictures with captions; seal icon alone |
| Notebook | not reachable | only StoreNotebook (a store object) opens it, and no game code activates that object; never seen in a save |
| Notebook, newspaper, labeler, commissary, Wild network, machines | missing | |
| Security inspection with seizure | verified | DEV `next CreateInspectionClient 0` + contraband: dialogue, Accept Inspection, rep toast, Incident Slip on the counter; its details: "1 item confiscated: L'ESSENCE Pheromone Perfume (200 Credits)". The "..." search beats were spoken as an empty "Security Inspector:" (fixed, re-test) |
| Report, alarm, arrest (ordinary customer and aug) | verified | session 3: shutter, officers, lines, fine, Incident Slip, light change |
| Aug Scanner | verified | session 3: battery moved in, scan on an aug: "The scanner sounds an alarm." |
| Lottery ticket after the draw | verified | session 3, DEV `lottery 3`: green and red numbers in the details |
| Security record | verified | session 4, DEV `next CreateMentorSecRecord`: the Mentor's lines, "Left for you on the customer's counter: Security Record", Read: investigation progress, expected sentence, suspected activities, operation, recommended action, case officer, officer's note, profile |
| Shootout | missing | |
| Rent not paid (grace), loan shark, mortgage | verified | day 14: "Don't pay the rent", the landlord's warning; loan shark intro (DEV `next CreateLoanSharkIntro`) and the Sunday mortgage offer (12000, 2000 down, 930 a week), three answers, payment; calendar: "The Loan Shark will come collect 930 Credit in payment in 6 Days", "Mortgage Payment" days |
| Endings | verified | session 3: bombed (DEV `bomb`); session 4: Lynched (DEV `waiting mob`, the morning mob described with the two figures beside the leader, as drawn), Repossession (mortgage refused); each with its text, picture description and the run summary. Others share the reader: hitman, sec, cartel_retired, arrest, buyout, sentinel, aug, reactor, execution, lou_bombed |
| Morning visitors (mob, sec, hitman, cartel, Lou) | partial | DEV `waiting <id>` (session 4): mob verified; the others share the announcement |
| Dr. Jackson (night location) | verified | session 4, day 20 and 23: place announced once with the tablet after it (no shotgun outside), stock on a wall board at the right (39 items, matches the screen), stock pages turn and speak once, Move to Negotiation counter, Buy 1 Items ("Minus 12 credits"), Return with its warning |
| Lou's story | partial | session 4 (DEV `next`): box drop announced ("Left for you on the customer's counter: Lou's Box of Toys."), its contents hidden until opened, collection with the gift choice, disguise (security colours, her face under a red beret), reveal, demand and cash settlement. Not run: bomb visit, morning visit, operative chain |
| Main-menu options window | verified | same reader |

## Sessions

### Session 1 (2026-12-14, build 0.1.0 DEV)
New game to the end of day 1: menus, store, tutorial, mentor, trading both ways, wanted list. Findings fixed in
session (see STATUS history).

### Session 2 (2026-12-14, build 0.1.0 DEV)
Saves 01_day2_morning, 02_day3_morning. Load game screen; end of day panel; calendar/report; clientele; reputation;
recorder; phone dialling; magnifier; wholesale purchase, transfer feedback, selling with profit shown; going out at
night (choice window, transit, dumping ground, scavenging); pause menu; options with key capture.
Findings fixed: dimmer panel announced as a section; Load Game Enter only expanded a plate; heading info tips lost;
duplicated label/control rows in options; slider named by its value; Return listed before Scavenge; empty Store
section outside; ground listed as "Backpack"; transfer and store-state changes were silent.

Session 2, later: F1 help verified in the store. Mentor's visual inspection tutorial reached (day 3 with the shutter
open): gifts announced, guide read (texts fine, example pictures silent), tray opened with the magnifier (pictures
silent). Findings fixed: the items' "price" shown for your own things on the customer's counter; a one-item list said
"first"; the gift message said "your side". Machine panels read their names twice (fixed, re-test).

Session 2, inspection: guide and tray verified on the Scavenger's counterfeit Hemingway pack (screens m045, m048,
m049). Confront with Seal Issues: "not Genuine, actually Counterfeit", then "Confront succeeded ... price now 42";
the intermediate price (50) is no longer spoken. PC requests (m047): reward bullets cleaned, "you have N of M" moved
before the reward. Fixed: "Status display, 594 credits credits"; prerequisite names ending in a period (".,");
tools/cmd.sh split "favor 3000" into two lines.

Session 2, endings: shotgun on the Scavenger (m052, m053): the raise was announced twice and the return to the store
repeated the whole store intro: the shooting screen is now an overlay and the patch announcement is gone. An empty
dialogue line ("Security Officer:") is skipped. Game over (m054) and run summary (m055) verified; the summary had
label and value split, the selected tab said "unavailable", the charts were silent: rewritten as RunSummaryScreen.

Session 2, documents and tools: newspaper (m056), Ribwich guide (m057), food stamp handbook (m058), AquaScan (m059,
m060), labeler (m061, m062), commissary (m063), exchange directive (m064). Fixed: a picture joined to an unrelated
caption (captions must be siblings); guide names now from the game's items; "Last Scan::"; liquid containers now say
"empty" or their fill in the summary.

Session 2, days 4 to 6 (DEV build, tools/skipday.sh): wanted posters read their own descriptions (compared by eye
with shots/m071 and the counter sprites: same drawings cropped to head and collar, sepia, so colours and clothes below
the collar are left out). Morning reports for days 5 and 6: "Bad: You've been robbed! ... was stolen!", insurance
lines, attractiveness. Found: the game's save leaves out the customer's counter (PlayerStore.SaveGame saves the back
counter, not frontInvinvElement). The mod now warns at closing time if anything of yours is still on that counter.
Verified day 7: "Still on the customer's counter: Business Card (Joe Wild), Mentor's Note: Events. The game does not
save that counter..."; after sleeping and reloading both were gone (not in the inventory either). Empty containers
now say "Empty inside." in their details (built).

Day 7, rent day: Joe Wild's introduction (+200 favor, network opened, card left on the counter), the Mentor's news
tip and display case advice, the Landlord ("Your answer, 2 items. The Landlord: Hello, do you have the rent? Pay Rent
(200)" / "Don't pay the rent"), paid: "Minus 200 credits, 361 total", "Your rent for the next week is 209". Fixed:
answers no longer read the game's wrapping brackets; "At the counter: Thief. Their goods: ..." gets its full stop.

Session 2, final reviews (docs/review_final_coverage.md, docs/review_final_parity.md) acted on. Built: morning
visitors announced with the faces actually drawn (lynch mob no longer called security); calendar drops future news
text, adds bar colour and start/end; PC request details list matching items with facts only; tablet stock pages and
barter offers turn with Left/Right; gun-order rows say met/not met; red totals only when the game shows red;
information dealer rows read; transit event title colours; bubble colours; wrong key says "still locked"; refusal
reasons from the game's drag tooltips; queue empty; power cut; bomb countdown; scavenging counters; Report light
changes; lamp result; aug scanner sound and charge colour; lottery green/red numbers; animal marks; touching items;
liquid tint; Dr. Jackson's counters as move targets; storage tab rename; dialogue settings closer; partial pick-up
of stacks (store grids hold one unit per slot, so only special containers stack); row controls named by their
row label. The aug portraits now all mention the pale pinpoint-pupil eyes the art shows (compared with ordinary
faces). Verified since: phone call, late-game panels, liquid colour, guide picture, card order, coordinator wording. Still
to verify: vending fill (no machine in the test store), lottery numbers, animal marks, bomb, aug scanner, power cut,
Report light change, tablet pages and gun orders, transit tone, scavenging counters, refusal reasons.

### Session 3 (2026-12-14, build 0.1.0 DEV)
Live save, days 12 to 16. Bargain panel; Report light; Dr. Jackson's stock pages (Left/Right, the counter follows the
page); Aug Scanner bought (details: energy line red, "Empty inside"; no battery, no scan); security inspection with a
seizure (DEV `next`, a new DEV command that puts any StoreClient factory's client first in the queue); loan shark intro;
landlord refused (grace); mortgage taken; barter offers; information dealer; Wild's Network purchases (Water Trading,
Gutterflow On Tap, Vending Machine); vending fill.
Findings fixed: the startup line came in the system language (moved to the first screen announcement, verified);
the Report light change was announced at every arrival (now settles until just after arrival); the tablet's "Negotiation:
<next customer>" came before "X comes to the counter" (the store screen refocused the tablet on its title change:
focus moves by the screen are now held while a customer changes over, verified); the empty tablet said "Negotiation:
Customer" (now "Negotiation interface. Nobody at the counter."); a blank bargain reputation line was a stop; the faucet
was listed before the tap upgrade; "Move to <machine window>" targeted the first slot (the battery); disabled moves give
the game's reason when it has one; unlock kits (Water Trading starter kit) were silent (now "Added to Negotiation
counter: ..." after the unlock line, re-test); barter rows "Wire, Wire, Wire, Wire" merged ("Wire, 4 of them", re-test);
the inspector's "..." beats; machine panels: "Control, empty" (a layout grid counted as storage) and the battery said twice.
Later in session 3 (days 16 to 19, all verified in game): unlock kits announced and grouped ("Added to Negotiation
counter: Rat ×6..." after Ranching); animals and fish named by the game's tooltip header ("Female Juvenile Rat, marked
Red", the red square seen on the counter); the inspector's "..." lines are silent; the vending window reads its battery
once and "Control" without "empty"; power cut (Power Service unticked): the morning and T say "no power" (the game's
_Darkness overlay is #7B4B06 at alpha 0x18, a faint amber tint, so the store is no longer called dark); night out:
transit title colour ("Fresh Dump (amber title)") and its details, scavenging counters after each search, finds,
satchel to the backpack slot (the move said "moved to." with no place: fixed, re-test), knife into the satchel, the
leave confirmation, the satchel back home; Commissary visit (its panel was "UICommissary": now "Commissary"); coming
home used to announce the old place ("Dumping Ground ... you are outside") and nothing at home: the store screen now
waits while in transit and is entered again at the new place ("Store. ... Store closed."); outside, the announcement no
longer mentions the counter and the shotgun (built, re-test). Aug tell heard on a real aug ("stands perfectly still,
without the slightest sway"; "Greetings. medical supplies required."). Bomb (DEV `bomb`, a new command): "A countdown
starts beeping on the counter.", the real game over (text and picture match shots/s3_039.png) and the run summary
(tabs, highlights). Save restored from probably_inaccessible-saves/03_day19_morning afterwards.
Session 3, last part (day 19, all in game): report on an ordinary customer (two Enters within 3 s): "Hmm?", rep toast,
"The Report button's light goes out.", "Alarm. The glass shutter comes down.", "Security officers come in.", the
officer's line, the customer led away, fine (minus 50), Incident Slip. Report on an aug (DEV `next CreateAugMed`): the
aug leaves, alarm, the officers' aug lines. Aug Scanner with an Energy Cell moved into its window: Activate on the aug,
"The scanner sounds an alarm."; Activate is gone afterwards (one scan per customer, as the game allows). Lottery ticket
(DEV `lottery 3`, the game's own InitLotteryTicketDebug): "Numbers in green: 03, 11, 19", "Numbers in red: 13, 28, 44".
Barter re-test: "Wire, 4 of them". Outside announcement re-test: "Dumping Ground. 2921 credits. Day 19. Store closed, you
are outside" (no counter, no shotgun); return home announced. Built, not re-tested: the officers' arrival line now
comes before their first line (prefix hook); the Aug Scanner window no longer adds "Empty." above "Empty Power,
battery"; a night location's own panel heading ("Scavenge") is kept as its name (the location title is used only for a
panel without one, the Commissary's). Live save: day 20 morning (2915 credits; mortgage payment 930 on day 21).

### Session 4 (2026-12-14, build 0.1.0 DEV)
Saves 04_day20_morning, 05_day21_morning, 06_day22_morning. Days 20 to 23.
Re-tests of session 3's built items, all verified: Aug Scanner window ("Aug Scanner, 2 items. Empty Power, battery"),
officers' arrival line before their first line, the dumping ground panel named "Scavenge", the backpack slot named
in the move report.
New in game (DEV `next`, `give`, `fill`, and a new `waiting <id>`): Security Record, gun orders (both kinds), chem
scanner, water strip, Lou's box drop, collection and gift, disguise and demand, the morning mob and Lynched ending,
the mortgage payment (paid, and refused: Repossession), Dr. Jackson as a night location (twice), day 21 report notes.
Findings fixed and verified: after closing an item menu, Ctrl+Up read the menu's last entry (the overlay return now
refills the details); gun stats "12(15)" now "Firepower: 12, base 15"; the bare manufacturer line ("Spacer") now
"Made by Spacer"; "Used.22 SR Casings" (TextClean ate the space before a leading period); the strip's bare "49.50%"
now "Purity: 49.50%"; "Used Water Testing Strip (Used) on..." (name taken before the game renames it); Lou's box
arrived silently (hooks on her placements); its contents were listed though closed, and opening it is what she checks
(TRACK_OPENED_TAG boxes stay unseen until opened); the tablet switching mode with the same customer (Lou's gift)
was silent (a header change now refocuses it); offer page turns said only "Choose offer: 2 / 4" (now with the offer)
and the navigator repeated a stale label after every page turn (items that speak their own adjustment are left
alone: tablet pages, guide pages, partial pick-up, labeler); barter goods received were silent ("Received: X, now
in Inventory."); outside, the bag in the backpack slot could not be focused or taken off (now the first item of its
section); at Dr. Jackson's, "A shotgun hangs behind the counter" was in the announcement and the tablet was spoken
before and after it; the nightly report's notes (stock the display case, payment due) were not read; Lou's disguise
portrait was described as a young man (it is her face under a beret; rewritten in all languages).
Built, not re-tested: outside, Ctrl+Enter off the ground fills the backpack before the pockets (at Dr. Jackson's it
goes to the negotiation counter, as the game does); stage directions lose their asterisks ("*wink*"); "worth about
1 credit" (singular).
Seen, left as is: the rats breed on the negotiation counter until moves say "no room there" (game state); on the way
home from Dr. Jackson the tablet still showed his interests for a moment before closing.

### Session 5 (2026-12-15, build 0.1.0 DEV)
Day 23 save (07_day23_morning) and five new games (08_scenario_starts). Screenshots shots/s5_*.png.
Worst finding, fixed and verified: **Backspace on the panel of a night place hid it with its Return button**, and the
player was stranded outside with no save (reproduced at the dumping ground, shots/s5_strand.png). The game never closes
those panels; now Backspace goes to Return and Enter leaves.
Descriptions: all 221 portraits checked against the art, then rebuilt to be neutral after the user's feedback (the old
ones described mostly the odd customers, which gave them away).
Percentages: bars were read from their ten steps ("Hunger: 80% (595/700)"); now from the numbers (549/700 = 78%).
Junker: opening a panel was silent, and so was what a tool yields; now "Access Panel, removed", "Received: Scrap Metal,
now in Inventory". Wires say where they run ("runs down, left, right"), compared with shots/s5_jk3.png.
Rat Wrangler: stats, marking pen ("marked Red"), serum, cage. Gene Scanner says on/off; gene and trait colours spoken.
Aquafarmer: pouring the jug, moving fish, one night (fed, aged, roe hatched into fry); fish left out of water die and
their details say "Dead".
Gunsmith, Chemist (live temperature), gun modding (refusals with measurements), selling to Dr. Jackson, the shootout,
Lou's bomb / morning visit / box / gift, the operative chain: pass.
Case Enjoyer's crate opening was mostly silent: now the crate and card, the spinning items, the last two names and the
Glass Shiv left behind are spoken.
Night place added by a game mod (DEV `modloc`): read beside the ground and pockets; its Close button (which would take
Return away) is not listed.
Not done: blindfold and sighted passes of a whole run.

Extra help page (later the same day), all in game: defaults off ("0 of 3 on", no Flagged goods section); page opened
from the store and the main menu, compared with shots/s5_xh1.png and s5_xh2.png, also in German and Russian; Escape,
Backspace and Close go back to its button; settings kept after a restart. Aids on: flagged list, "Inventory, 2 stolen or
contraband", goods the customer buys (Foreman, Eleanor, the Elder; the tablet agrees, shots/s5_xh3.png), "You own
nothing they buy" (Case Enjoyer).
Found and fixed: the flagged list named contraband inside boxes never opened (DEV `toybox`: now left out until opened);
Escape handled by a mod screen could also reach the game in the same frame and close the window below; toggles in the
mod's group were said twice.
Switches heard: position, worth (moves to the details), money (silent, M still says it), live readings (96 to 90 degrees
in silence). Tutorial hints: the switch was set off; no hint was due while it was off, so its silence was not heard.

Main menu pages (2026-12-15, after the user's report), compared with shots/s6_*.png, English and German. Found and fixed:
the warning box over the Mods page was never mentioned; the Mods page was loose controls; the welcome panel opened on
"XButton" without its text and hid the privacy link; the credits were announced as "credits" with roles and names apart;
Load Game did not say there were no saves. Two faults for every text field: the Enter that ends typing started it again,
and Unity kept an unseen control selected afterwards, so arrows and Enter also worked the game's own buttons (the
language changed to German that way). Escape while typing now leaves the field and not the page.

### Session 5, continued (2026-12-16, build 0.1.0 DEV, then 0.2.0)
Day 23 save. Exact positions and the tester's feedback on quick moves: results in STATUS.md and in the coverage table.
Automatic check of the positions menu against the game (`postest`): 621 items, 0 faults, also inside the open recycler,
ruined machine, ammo press and eel tank. Heard in all 8 languages.
Two false alarms worth knowing: an item gone in the morning was a burglary ("Bad: You've been robbed!" in the Nightly
Report), and a game gone silent was a DEV command changing the language inside the store, which players cannot do.
