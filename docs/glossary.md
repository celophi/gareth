# Glossary: the ubiquitous language

These are the terms Gareth's code, tests and documents use.
They follow the game client's own names.

| Term | Context | Meaning |
| --- | --- | --- |
| **Account number** | Shared kernel | The server's own sequence number for a device, starting at 1. Every other id is derived from it, so they never change and never repeat |
| **Device account** | Identity | A device registered with the Gree Game Library (GGL). It is created by GGL `initialize` and identified by its GGL uuid |
| **GGL** | Identity | Gree Game Library: the Java platform layer of the client. It handles device identity, moderation (name filtering) and payment. It talks plain JSON on `/v1.0/*` |
| **GGL uuid** | Identity | The device account's GGL identity: 32 hex characters, issued by `initialize`. The client sends it as `xoauth_requestor_id` |
| **Device public key** | Identity | The RSA public key a device sends at `initialize`. The device signs its later GGL requests and all its game requests with the matching private key |
| **Request signature** | Identity | What a device signs a request with: `oauth_signature` on GGL requests, `x-signature` on game requests. The server checks it with the device public key, and accepts each game request once, within 5 minutes of when it was sent. `client/id` is the exception: the game sends it before its clock is set, so only its signature is checked |
| **x_uid** | Identity | The device account's GGL user id, a 16-digit decimal: 1000000000000000 + account number. The client caches it and refuses a different one later |
| **Player** | Players | A game account, which the client calls the *user*. It is enrolled by `client/id` the first time a device reaches the game |
| **User id** | Players | The player's id as the game client knows it: 1000000 + account number. The client sends it as `x-player-id` after `client/id` and shows it as "Player ID" |
| **Enroll** | Players | Create the player for a device account. It happens once: enrolling again returns the same player |
| **Player profile** | Players | A player's name, comment, gender and favourite master character |
| **User status** | Players | The client's summary of a player: profile, user rank, stamina, event stamina, selected party and registration time |
| **User rank** | Players | The player's level and experience |
| **Weapon** | Characters | What a character fights with. Each character has a default weapon and may change to an owned custom weapon of the same type and identity; weapons taken off stay owned |
| **Stamina** | Staminas | The resource that quests cost. It comes back over time up to a cap set by the player's rank (20 at rank 1); event quests use a separate event stamina |
| **Quest campaign** | Quests | A period of the game's data in which quests of an episode or chapter cost less stamina, for example half |
| **Tutorial** | Tutorials | One tutorial step, by master tutorial id. A player's completed tutorials only grow: new ids are merged in, never replacing the list |
| **Master data** | Master data (planned) | The game's static tables (characters, quests, lotteries and so on), shipped with the client. The server must agree with them |
| **Equipment** | Equipments | One piece of gear a player owns, with its own rarity, level, main option and sub-options. At most one character wears it |
| **Main option** | Equipments | The stat a piece always gives, which the game shows as *Main Stat* |
| **Sub-option** | Equipments | An extra stat on a piece, which the game shows as *Bonus Stats*. The rarity decides how many a piece can start with |
| **Upgrade** | Equipments | Spend upgrade stones and lucre to raise the level of a piece. The client calls it *refine*. At levels 4, 8, 12, 16 and 20 the piece gets a new sub-option, or one it has grows |
| **Upgrade stone** | Equipments | An item that gives a piece experience: small 10, medium 50, large 100. The game shows them as *Altena Alloy (S)*, *(M)* and *(L)* |
| **Reset** | Equipments | Spend hammers and lucre to take a piece back to level 1, re-roll its default bonus stats and remove the others |
| **Lottery equipment** | Equipments | A reward that is rolled when it is given: a piece of equipment, or a fixed reward such as an item |
| **Item** | Inventories | Something a player holds an amount of, by master item id, such as upgrade stones |
| **Point** | Inventories | A currency a player holds an amount of, by master point id |
| **Lucre** | Inventories | The point that quests and sales pay, and that upgrades cost, master point id 401010001 |
| **Battle item** | Inventories | An item a party takes into a fight, such as a candy. The client reports how many were used when the quest ends |
| **Treasure chest** | Quests | A chest on a quest's map. Each one pays its content once, after a clear, and the player's quest record remembers it |
| **Mana board** | ManaBoards | A character's board of stat panels, seven chains of 14. Unlocking a panel costs crystals of the character's element and raises one stat for good |
| **Crystal** | Inventories | An item that unlocks mana board panels, in three grades for each of eight elements, plus one that works for every element, the *Benevodon Prismacoin*. The game names the others after the element's spirit and the grade, such as *Salamando Copper*. The spirits are Gnome (earth), Sylphid (wind), Undine (water), Salamando (fire), Shade (dark), Lumina (light), Luna (moon) and Dryad (wood), and the grades are Copper, Silver and Gold |
| **Upgrade item** | Inventories | An item that makes a character, memory gem or piece of equipment stronger: Experience Tomes, Altena Alloys, Echo materials (Seed, Sprout and Bloom), crystals, Awakening Orbs and serums |
| **Harvest** | Lotteries | What the game calls a summon: a shop that draws allies or memory gems for spirit crystals or tickets. Most are open for a few weeks |
| **Harvest ticket** | Inventories | An item that pays for one harvest, such as the *4★ Ally-Echo Harvest Ticket*. Each ticket works in its own harvest only |
| **Inventory item** | Inventories | An item the dashboard can change the quantity of: the upgrade items, the AP and SP Fillers, the boost items and the harvest tickets |
| **Boost item** | Inventories | An item you switch on before a quest. A Curious Cookie doubles the ally EXP for winning, an Ample Incense the Lucre. Drops and treasure chests are not doubled |
| **Serum** | Inventories | An item that raises one stat of a character for good: Health, Magic, Strength, Constitution, Intellect, Spirit or Luck Serum. The game's data calls it *status water* |
| **Trader point** | Inventories | A point that draws in one harvest earn, spent in that harvest's own shop. The game shows it as *Trade Pts*, and its data calls it a lottery point item |
| **Balance edit** | Inventories | A change an administrator makes to a balance on the dashboard: the amount shown when the page loaded, and the new one. It's refused if the player's balance has changed since |
| **Balance** | Inventories | The total a player has of one item or point. Responses to the client carry balances, not the amount that was just gained |
| **Wallet** | Inventories | A player's gems, items and points, and the rules for spending them: it refuses what the player can't pay before taking anything, and records each gem spend for the usage log |
| **Usage log** | Inventories | The game's list of a player's spirit crystal spends: each one's amount, a reason the player can read and when, from the last three months, newest first. The client calls it the *Spirit Crystal Usage Log* |
| **Owned part** | Players | One area of a player's data and its rules, held by the player and saved with it, never on its own. Parts never call each other: the player coordinates. The parts are the wallet, armory, roster, party book, quest log, stamina bars, gift box, lottery book, exchange ledger, login bonus calendar, memory gem case, mission log, abyss log, episode ticket book, ranking log, tutorial log, link level book, weapon level book, helper log and invitation |
| **Tutorial log** | Tutorials | A player's completed tutorials. It only grows: completing tutorials adds the new ids and reports which were new |
| **Armory** | Equipments | A player's equipment pieces and the next piece number, with the rules for locking, upgrading, resetting and selling a piece |
| **Roster** | Characters | A player's characters (the three starters' progress and the others), the next character number, kept weapons and mana boards, with the rules for experience, serums, weapon changes and panels |
| **Party book** | Parties | A player's seven parties, five co-op parties, support party and ranking parties, the selected party and co-op party, and the rule for recommending a party |
| **Quest log** | Quests | A player's quest records, the battle in progress and the drops last paid, with the rules for drops, treasure chests and missions |
| **Stamina bars** | Staminas | A player's normal and event stamina, with the rules for regeneration, charging a quest, refills and the rank-up refill |
| **Gift box** | Gifts | A player's gifts and box extensions, with the rules for receiving gifts, extending a box and holding a character when the box is full |
| **Operator gift** | Gifts | A gift sent from the dashboard to one player or to everyone, with one of the game's own reasons |
| **Invitation** | Invites | Who invited a player to *Friends of Echoes*, and how many invite rewards the player has been sent for each condition |
| **Lottery book** | Lotteries | A player's record of each lottery: draws, the current step and points |
| **Exchange ledger** | Exchanges | A player's record of each shop exchange, with the limits and when they reset |
| **Login bonus calendar** | LoginBonuses | A player's record of each login bonus, with the rule for which day comes next, once per game day |
| **Resume** | Quests | Pick a battle back up after the app closed mid-fight. The player's battle in progress keeps its party, boost items, enemies, revives used and helper, and sign-in sends them back so the game can ask "Resume quest?". Declining it ends the battle |
| **Revive** | Quests | Spend spirit crystals to stand a fallen party up again, as many times as the quest allows. The game calls it a continue |
| **Memory gem** | MemoryGems | A gem a character wears for stats and a passive skill. Each story episode gives one, and gems are levelled with gem exp items, limit broken with copies and sold |
| **Memory gem case** | MemoryGems | A player's memory gems and the next gem number, with the rules for locking, equipping, levelling, limit breaking and selling them |
| **Limit break** | Characters | Use copies or material characters to raise a character's level cap |
| **Evolve** | Characters | Use characters of the same rarity to raise a character one star |
| **Awaken** | Characters | Spend Awakening Orbs and lucre to raise a fully grown ★5 character to ★6 |
| **Mission** | Missions | A goal such as "clear 3 quests" that pays rewards and mission points once received. Daily missions start again each game day; some open only when an earlier one in their chain is received |
| **Mission log** | Missions | A player's mission records and bingo sheets, with the rules for counting progress, receiving rewards and the daily restart |
| **Mission point** | Missions | The point that received missions pay, master point id 401020004. Enough of them raise the mission level, which pays its own reward |
| **Bingo sheet** | Missions | A 3 × 3 card of missions. Each new line of received cells pays a line reward, and a full card pays a sheet reward and opens the next card |
| **Title** | Players | A trophy a party shows, and the trophy whose effect the party uses; the game calls them *Trophies*. Some missions give one |
| **Party** | Parties | Up to three slots, each with a main and a sub character. A player has seven parties |
| **Co-op party** | Parties | A party for co-op play: three slots, one character each. A player has five |
| **Support party** | Parties | The character a player lends to others for each element: one slot per attribute |
| **Recommended party** | Parties | A party filled with the player's strongest characters of one element, or of any element: highest rarity, then level, then limit breaks, and one copy of each character |
| **Power** | Parties | A number for how strong a character is, which the client calls its *score*. The server works it out from the character's stats at its level, limit breaks and awakening, plus its Mana Board, Stat Serums, memory gem and gear, each stat weighted by the game's data. A party's power is the sum of its characters' |
| **Tower** | Quests | Twillwool Tower: an episode whose chapters are floors, two to a card. The first clear of every tenth floor pays a floor reward |
| **Floor reward** | Quests | What a tower or abyss pays the first time a card that reaches a reward floor is cleared |
| **Abyss** | Abysses | The Gingham Riftspire: a tower climbed with tries. Each character can be used a limited number of times between checkpoints |
| **Abyss log** | Abysses | A player's record of each abyss: where the player is, the last checkpoint, tries used and bought today, and how often each character was used since the checkpoint |
| **Try** | Abysses | One go at an abyss, from *Enter* until a floor is lost or the player retreats. A lost floor keeps the player's place, so the next try goes on from there. A player gets a set number of tries each game day and can buy more with spirit crystals, up to a daily limit. The client calls them challenges and tickets |
| **Checkpoint** | Abysses | The last floor of a section, every tenth floor. Clearing it pays its floor reward and clears the use counts, and the try goes on into the next section. Retreating goes back to the last checkpoint |
| **Section** | Abysses | Ten floors of an abyss, ending at a checkpoint. The client shows one section at a time |
| **Quest stage** | Abysses | The stage of a floor a try has reached, counted from 1. A lost try keeps it, so the next try goes on from there |
| **Game calendar** | Shared kernel | The date the game is shown: today, or a whole number of weeks earlier so old events open again. Only what goes to and from the game moves; stored times stay real |
| **Original year** | Calendars | The time the game ran, from its launch on 27 April 2022 until it closed on 15 May 2023 |
| **Replay** | Calendars | Showing the original year from launch, a day at a time, and starting over when it ends. A new server does this |
| **Event** | Events | A quest episode that is open for a while, by master event id. Every event in the game's data is a ranked event |
| **Play limit** | Quests | How many times an episode can be won before it resets: daily, weekly or never. Most episodes have none |
| **Episode ticket** | Quests | A player's count of wins of a limited episode in the current day or week. The client calls it a quest episode ticket |
| **Episode ticket book** | Quests | A player's episode tickets, with the rules for refusing a start when no tries are left and using a try on a win |
| **Ranked event** | Rankings | An event whose quest is scored. Players are ranked by their best score, and rank rewards are paid once the results are out |
| **Ranking party** | Parties | A party used only for one ranked event's quest: seven for each, always three slots. A half party has no subs |
| **Ranking run** | Rankings | One scored finish of a ranked quest: the score, the clear time, when it was set, and the party that set it |
| **Ranking log** | Rankings | A player's record of each ranked event: the best run, the players reported, and whether the rank reward was paid |
| **Ranking board** | Rankings | Every player's best run in one ranked event, highest score first, an earlier run first on a tie |
| **Friendship** | Friends | Two players and where they stand: applied (waiting for an answer) or friends. Kept apart from both players, one per pair. Denying, cancelling and unfriending remove it |
| **Friend list** | Friends | One player's friendships, split into friends, applications sent and applications received |
| **Helper** | Friends | A friend whose support party joins a quest. The client calls it a supporter |
| **Co-op room** | Coop | A room for up to three players to play one quest together: its number, host, guests, removed players and settings. Kept apart from the players. Only the host changes it, and a guest takes it over when the host leaves |
| **Photon** | Coop | The game networking service co-op battles go through. Each server uses its operator's own Photon app |
| **Helper log** | Friends | A player's record of which friends they used as a helper on the current game day. Each friend helps once a game day, at most three a quest |
| **Lottery** | Gacha (planned) | A gacha banner. A draw picks rewards by the lottery's rate groups |
| **Request record** | Operations | One logged client request: time, method, path, status, duration and player id |
| **Link level** | Characters | How close the player is to one character identity, which the game shows as *Character Bonds*. It grows as that character fights, and each level has a reward the player collects |
| **Link level book** | Characters | A player's link levels, with the rules for gaining bond experience in battle and collecting level rewards once |
| **Weapon level** | Characters | The player's skill with one kind of weapon, such as Sword or Staff, shown on the *Profile* screen. It gains experience when allies using that kind of weapon win a battle |
| **Weapon level book** | Characters | A player's weapon levels, with the rule for gaining experience and levelling up |
| **Event points** | Quests | The points an *EP Trader* takes, which the game calls *EP*. An event's quests pay its *EP*, or its *High Level EP* on the harder difficulty, with a bonus for the clear rank and for each bonus ally in the party. *Ranking EP* and *Main Quest EP* have EP Traders too |
| **Bonus ally** | Quests | An ally that raises the event points an event's quest pays, at the limit break count the event names. The game shows the total on the party screen |
| **Drop trials** | Quests | How many times each enemy drop group is rolled. A campaign can raise it, so the *Stat Serum* quests roll twice |
| **Data transfer** | Identity | Moving a player to another phone. The old phone gets a transfer code and sets a password; the new phone enters both, and the player's device account then takes the new phone's key |
| **Transfer code** | Identity | The 12-character code a player's data transfer is found by. It is locked after five wrong passwords, and is used up by the transfer or by deleting the user data |
