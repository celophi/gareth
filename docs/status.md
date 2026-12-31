# Status

Everything under *What works* has been played on a phone. Little beyond it has been tested, so a feature this page
doesn't mention may not work either.

## What works

**Story and quests**

- The opening, the tutorials and the whole of Season 1 of the story, chapters 1 to 8. Season 2 was played as far as
  3-2. It uses the same kinds of quests and rewards, so the rest should work too.
- Full auto stands still in Scout Quests (4-5, 5-5, 6-6, 7-6), so play those by hand.
- Full auto gets stuck in 4-3 at a cliff: walk right along the lower path and up the gap between the cliffs, then
  it carries on. 8-8 needs strong allies.
- Story scenes and battles, results screens, treasure chests, battle items and enemy drops.
- Quest missions (clear rank, nobody fainting, no revives, best combo, special and element attacks, no items used),
  and reviving a party with spirit crystals. The combo, attack and item ones are in the game's data but no quest uses
  them, so they haven't been seen.
- Quests that can only be played a few times a day or a week.
- Picking a battle back up after the game closes mid-fight.
- Stamina: quests cost it, it refills over time, and AP Fillers or spirit crystals top it up. Operators can turn the cost
  off with `GARETH_CHARGE_STAMINA` ([configuration](configuration.md)).

**Characters**

- Summons with spirit crystals or tickets, at the game's prices, including the half-price first ×10 and step-ups. The
  ones for spirit crystals only open on their original dates, so the game must show a date in the original year. A new
  server does ([the game's date](tools.md#the-games-date)).
- The original's [launch rewards](launch-rewards.md), sent once to every player as eight gifts: Spirit Crystals, Primm
  (Strong and Sweet), Seamless Synergy, two icons and Awakening Orbs.
- Levels from battles, Experience Tomes and Stat Serums.
- Boost items: a Curious Cookie doubles the ally EXP of a quest and an Ample Incense its Lucre. One of each is used up
  when you win ([what we know](original-game-accuracy.md#g31-when-boost-items-are-used-up)).
- Limit breaking, evolving, awakening and selling.
- Weapons: changing, swapping and locking, and weapon experience.
- Mana boards, with spirit crystals standing in for missing crystals.
- Memory gems: equipping, levelling, limit breaking and selling.
- Link levels (*Character Bonds*) and their rewards.
- Power, on every party screen and for helpers. It matches every case we could check in videos of the original game.

**Parties and equipment**

- Parties, co-op parties and the support party, and the *Recommended* button.
- Equipment drops, and wearing, locking, upgrading, selling and resetting it.

**Rewards and shops**

- Player rank, the beginner and everyday login bonuses, and the gift box. Rewards the game sends to the gift box go
  there, with the reason it shows, such as login bonuses and treasure chests. Gifts run out after 30 days, as in
  the original, except things that didn't fit in a full box.
- Missions: daily, regular and special, the beginner and event bingo cards, mission points and levels, and their titles
  and gear. Missions for gear set effects and event points were seen in the game. The ones for ranked event
  scores, and for evolving or limit breaking one named ally, are built but haven't been seen yet. If the game's date
  is before 20 December 2022, the two tower tiles of Newbie Bingo count the tower of that time. Open it from the quest
  screen: tapping the tile leads to the later tower and says "Quest is locked."
- The Lucre Shop and the traders. Items, lucre, gems and trade points are kept, and items can be sold.
- Buying more ally slots.
- The notice board, with [notices](notices.md) you write on the dashboard.
- Changing a player's name (up to 9 characters, as in the game), stamina, Lucre, free spirit crystals, Spell Shards, event
  points, trader points, upgrade items, AP and SP Fillers, boost items and harvest tickets on the dashboard, and raising
  their login days. The player may need to restart the game to see it.
- Gifts from the dashboard, to one player or to everyone: spirit crystals, Lucre, upgrade items, AP and SP Fillers,
  boost items, harvest tickets, allies and memory gems. They arrive in the gift box with a reason you choose. Only what the game had brought out by the date
  it shows can be sent.
- The spirit crystal shop opens with nothing to buy, and its usage log lists the last 3 months of spending.

**Events and other modes**

- Twillwool Tower, and the Gingham Riftspire (the abyss) with its daily tries, retreats, checkpoints and boss damage.
- The original year again, from launch until the game closed, with its events and harvests opening and closing as they
  first did, over and over ([the game's date](tools.md#the-games-date)). Starting over was tried on a phone, but nobody
  has played a whole year through.
- Old events, by setting the game's date on the dashboard: story events,
  treasure rushes, boss rushes, gift quests, challenges and gear dungeons, with event points and the EP Trader.
- Ranked events, with their party, scores, rankings, reports and rank rewards.
- Co-op, once you've [set up a Photon app](coop.md): opening a room, the *Room List*, joining by number, playing a
  quest together, the results screen with the other players, the host removing a player, and a guest taking over
  when the host leaves. A win pays its rewards, event points and co-op missions. A host can start alone, but the
  quests are made for three players. Co-op quests can also be played solo. Chat stamps work in rooms and in battle: everyone has the 10 basic ones, and stamps from login
  bonuses are added.
- The campaign that doubles *Stat Serum* drops, and Knitwit Icons.

**Friends and accounts**

- Friends: search, suggestions, requests, profiles, the home badge, the friend limit and friend missions.
- Friends as helpers in training, event and high level quests, once each a game day.
- *Data Transfer* to another phone, and *Delete User Data*.
- *Friends of Echoes*, the invite campaign: your code, entering a friend's code, and the rewards when invited
  friends clear chapters 1, 3 and 5. It only runs on its original dates, August 2022 to February 2023, so set the
  game's date back to see it ([the game's date](tools.md#the-games-date)).
- *Email Registration* opens Square Enix's old sign-up page, which no longer works, and counts its mission. That
  mission unlocks after chapter 2-11.
- Operators can add words that player names can't contain, with `GARETH_BLOCKED_WORDS`
  ([configuration](configuration.md)).

The day changes at 4 am in the player's region, as in the game.

## What doesn't work

- **Buying spirit crystals.** Players get them from login bonuses and quests.
- **One date for everyone.** The game's date is set for the whole server, so every player sees the same events.
- **Event login bonuses.** They only run on their original 2022 and 2023 dates. With the date set back, three were seen
  and paid.
- **More tries.** No quest in the game's data sells more tries, so the button does nothing.
- **Security.** The server checks every request comes from the player's own phone, but the phone works out its own
  quest results, so players can cheat. Nobody has reviewed Gareth's security. Only let people you trust in.
