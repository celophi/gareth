# Accuracy compared with the original game

Echoes of Mana closed in May 2023. The game's data files survive, but the rules that ran only on its servers don't.
Gareth has to recreate those rules from evidence such as videos, screenshots and player posts.

This page lists 31 of these rules, what Gareth does for each, and the evidence behind it. It is for players and server
operators. If you have evidence that a rule is right or wrong, please [report it](#report-evidence).

| Status | Meaning | Rules |
| --- | --- | --- |
| [Unconfirmed](#unconfirmed-rules) | We chose a value. The evidence we have doesn't show what the original used | 5 |
| [Partly confirmed](#partly-confirmed-rules) | Some evidence supports what Gareth does, but not enough to be sure | 4 |
| [Confirmed](#confirmed-rules) | Videos, screenshots, player tests or the game's data support what Gareth does | 22 |

## Report evidence

1. Find the rule's number on this page, such as **G20**.
2. [Open an issue](https://github.com/celophi/gareth/issues/new?template=evidence.yml) with the number and your evidence.
   You can also open a pull request that changes this page.

Useful evidence comes from the original game, before it closed:

- a screenshot
- a video, with the time to look at
- a guide, wiki page or forum post from that time
- an official notice

If you only remember how something worked, report it and say that it is from memory. Don't send any of the game's files.

## Unconfirmed rules

### G11: HP bonus from wearing the Cotton and Holly sets together

- **Question:** A full Cotton set and a full Holly set each give HP +20%. When an ally wears both, did the original round
  each bonus up separately, or add them to 40% and round once?
- **What Gareth does:** Rounds each bonus up separately. An ally with 1,001 HP gets 201 + 201 = 402 extra HP. Rounding
  once would give 401.
- **Effect if wrong:** The ally's power is at most 1 too high.
- **Evidence so far:** The original rounded the stats of each piece of gear separately. We found no example that shows how
  it rounded two sets.
- **Evidence needed:** One ally wearing both full sets, with their stats, gear and power all visible.

### G20: Players in the *Similarly Ranked* list

- **Question:** Which players did *Friends* → *Search* → *Similarly Ranked* show, and how many?
- **What Gareth does:** Shows up to 10 players whose rank is closest to yours. It leaves out your friends and anyone with a
  friend request to or from you.
- **Effect if wrong:** The list shows different players, or a different number of them.
- **Evidence so far:** In December 2022, [a player](https://krsw.5ch.io/test/read.cgi/gamesm/1670541033/242) searched by
  similar rank and found [someone at rank 63](https://i.imgur.com/qdFfr60.jpg), but didn't give their own rank. The limit
  of 10 comes from the *Suggested* list (G19).
- **Evidence needed:** A screenshot of the list that also shows your own rank.

### G22: Words blocked in player names

- **Question:** Which words did the original refuse in a player's name?
- **What Gareth does:** Blocks no words, unless the server operator lists some in `GARETH_BLOCKED_WORDS`
  ([configuration](configuration.md)).
- **Effect if wrong:** Players can choose names that the original refused.
- **Evidence so far:** None. The game downloaded the list from the original server, and we found no copy.
- **Evidence needed:** Any name that the original refused.

### G24: Time before an abandoned co-op room leaves the *Room List*

- **Question:** If the host lost their connection or closed the game while alone in a room, how long did the room stay in
  the *Room List*?
- **What Gareth does:** Removes the room 1 minute after it last heard from the host's game, which normally reports every
  10 seconds.
- **Effect if wrong:** Players see, and try to join, abandoned rooms for a longer or shorter time than in the original.
- **Evidence so far:** [A player](https://krsw.5ch.io/test/read.cgi/gamesm/1672140651/508) saw a room in the list that they
  had been hosting until just before. They didn't say how long it stayed.
- **Evidence needed:** A video that shows when the host left and when the room disappeared from the list.

### G31: When boost items are used up

- **Question:** Were a Curious Cookie and an Ample Incense used up when a quest started, or only when it was won?
- **What Gareth does:** Uses one of each when you win. If you lose or leave the quest, you keep them. Only the EXP and Lucre
  for winning are doubled, not drops or treasure chests.
- **Effect if wrong:** Players keep boost items that the original would have taken.
- **Evidence so far:** The game can update your items as soon as a quest starts, which would fit using them up at the start.
  In May 2022, [a player](https://krsw.5ch.io/test/read.cgi/gamesm/1652258309/629) had used up their boost items but the
  boost stayed on, and the next quest ended in an error. Neither shows what happened after a loss.
- **Evidence needed:** A video or screenshots that show the number of boost items before a quest and after losing or leaving
  it.

## Partly confirmed rules

### G5: Which bonus stat an upgrade adds

- **Question:** When an upgrade adds a new bonus stat to a piece of gear, how is the stat chosen?
- **What Gareth does:** Picks one of the stats the gear doesn't have yet, each with the same chance.
- **Evidence so far:** Videos show 8 added stats, of 7 different kinds. That fits equal chances, but 8 is too few to be
  sure.
- **Evidence needed:** More recordings of upgrades that add a bonus stat.

### G13: When a friend's helper can be used again

- **Question:** After you use a friend's helper in a quest, when can you use that friend's helper again?
- **What Gareth does:** Lets you use each friend's helper once a day. This resets at 4:00 am in your region.
- **Evidence so far:** [A player](https://krsw.5ch.io/test/read.cgi/gamesm/1651934786/980) thought the limit was once a day.
  The game grays out a helper when the server says you have already used it.
- **Evidence needed:** Screenshots of the same helper grayed out, then available again, with the times.

### G25: Co-op rewards compared with playing alone

- **Question:** Did clearing a quest in co-op give different rewards from clearing the same quest alone?
- **What Gareth does:** Gives the same quest rewards for both. Co-op missions have their own rewards.
- **Evidence so far:** A player asked this, and [another answered](https://krsw.5ch.io/test/read.cgi/gamesm/1651483132/631)
  that the rewards were the same. [Players on Reddit](https://www.reddit.com/comments/ufo62h) knew of no extra rewards.
- **Evidence needed:** Results screens for the same quest, played both ways.

### G26: Error messages

- **Question:** Which error message did the original show for each problem?
- **What Gareth does:** Shows the message in the game's own list that best fits the problem, or a general error if none
  fits.
- **Evidence so far:** We found the original's message for the 7 problems below. Gareth shows the same one for each.
- **Evidence needed:** A screenshot of any other error, and what caused it.

| Problem | Error code | Source |
| --- | --- | --- |
| The ally can't use that weapon | S1-12000005 | [Screenshot](https://i.imgur.com/zrBCL3y.jpg) |
| No AP refills left today | S1-10000031 | [Reddit post](https://www.reddit.com/comments/udh53k) |
| No tries left on a daily quest | S1-10000013 | [Screenshot](https://i.redd.it/a94s2l1kruw81.jpg) |
| The server is busy | S1-1000005 | [Screenshot](https://i.imgur.com/OVanwxU.jpg) |
| The other player's friend list is full | None shown | [Video, 48:42](https://youtu.be/h0Fhn1ojWjw?t=2922) |
| The other player has too many friend requests waiting | None shown | [Video, 48:52](https://youtu.be/h0Fhn1ojWjw?t=2932) |
| You already sent that player a friend request | None shown | [Closed beta video, 32:58](https://youtu.be/TfhrkmzwsSQ?t=1978) |

## Confirmed rules

"Equal chances" below means that the results we counted fit equal chances. Small differences are still possible.

### Gear

| # | Rule | What Gareth does | Evidence |
| --- | --- | --- | --- |
| **G1** | Which piece of gear drops | Every piece that can drop in that quest at that star level has an equal chance | 115 drops: 65 on players' result screens ([example](https://i.imgur.com/NwhlqXs.jpg)) and [50 in one video](https://youtu.be/Fk2lTY3wR_U) |
| **G2** | Main stat of a necklace, ring or pair of boots | Every main stat that the piece can have has an equal chance | [A player's count](https://krsw.5ch.io/test/read.cgi/gamesm/1657362525/547) of about 200 drops |
| **G3** | Bonus stats on new gear | Every bonus stat that the piece can have has an equal chance. The piece's own main stat is left out: hats never get flat HP, robes never get flat CON and bracelets never get flat SPR | 160 bonus stats on [50 drops in one video](https://youtu.be/Fk2lTY3wR_U). None repeats the main stat |
| **G4** | Value of a new bonus stat | Every value from the lowest to the highest has an equal chance. Percentages go up in steps of 0.1% | The lowest and highest values are in the game's data. All 160 bonus stats in [the same video](https://youtu.be/Fk2lTY3wR_U) are within them and spread across the whole range |
| **G6** | Which bonus stat an upgrade raises | Each bonus stat on the gear has an equal chance | 160 upgrades counted in videos. In [the longest](https://youtu.be/ALooGzyTEv0), one piece was reset and upgraded 22 times, and its four stats went up 16, 16, 19 and 12 times |
| **G7** | How much an upgrade raises a bonus stat | By a random amount from the same range as a new bonus stat | 43 upgraded stats in players' screenshots, and [a player's own finding](https://krsw.5ch.io/test/read.cgi/gamesm/1652065266/770) |
| **G27** | When a bonus stat is shown in gold | When its value is in the top 10% of its range. For CON on 5★ gear (3.4% to 4.6%), that is 4.5% and 4.6% | [A video](https://youtu.be/Fk2lTY3wR_U?t=31) lists the gold values for 5★ gear. All 160 bonus stats in it have the expected color |

### Allies, weapons and summons

| # | Rule | What Gareth does | Evidence |
| --- | --- | --- | --- |
| **G8** | Summon chances within a group | The game's data sets the chance of each group. Every ally or memory gem in a group has an equal chance | This gives the chances that the original displayed: 1.5% for one featured ally and [0.75% each for two](https://gameappch.com/eom/archive/432/) |
| **G9** | Weapon experience from a battle | A win gives each weapon type 1 point for every main or sub ally using it. A loss gives none | Players' tables of [battles needed for each level](https://i.imgur.com/32Bh5cQ.png) match the game's data |
| **G10** | Bond experience from a battle | A win gives 1 point for each main or sub ally. Two copies of the same ally count once. A loss gives none | The same tables, and [a player's test](https://krsw.5ch.io/test/read.cgi/gamesm/1651892084/821) with two copies |
| **G16** | Allies you start with | Honeycomb (2★) and Duffle (2★), both at level 1, join the hero | [A press review](https://dengekionline.com/articles/126764/), and two players' ally lists from launch at [rank 1](https://i.imgur.com/hQzgd4V.jpg) and [rank 2](https://i.imgur.com/fXMFrKo.jpg) |
| **G17** | Receiving a weapon you already own | Ignores the second copy. This shouldn't happen in normal play | In the game's data, each of the 68 reward weapons has only one source, which can be claimed once |

### Daily resets, login bonuses and gifts

| # | Rule | What Gareth does | Evidence |
| --- | --- | --- | --- |
| **G12** | When the daily count of AP refills resets | At 4:00 am in your region | Players' posts [on Reddit](https://www.reddit.com/comments/udrb4f) and [on 5ch](https://krsw.5ch.io/test/read.cgi/gamesm/1651080308/621) at launch |
| **G14** | When the everyday login bonus starts for a new player | On the first day, at the same time as the beginner bonus | [A rank 1 player's gift box](https://i.imgur.com/rYNEa6z.jpg) on launch day holds the first day of both |
| **G15** | How long gifts stay in the gift box | 30 days. Items sent there because your storage was full never expire | Gift boxes with 29 or 30 days left on [chest gifts](https://i.imgur.com/Geb6Bz1.jpg), [login bonuses](https://i.imgur.com/rYNEa6z.jpg), [ranking rewards](https://i.imgur.com/xT0YLLP.jpg), [packs](https://i.imgur.com/ItPPBDu.jpg) and [apology gifts](https://i.imgur.com/3opZfRY.jpg). Allies that didn't fit are marked ["No Limit"](https://youtu.be/87-ha2uSu_U?t=355) |
| **G30** | How the launch rewards arrive | As eight gifts with the reason "Pre-registration reward", at a player's first sign-in. See [Launch rewards](launch-rewards.md) | The game's data marks all eight as gifts with that reason. [A rank 1 player's gift box](https://i.imgur.com/rYNEa6z.jpg) on launch day holds eleven gifts, three of them from the login bonuses. That players got them at their first sign-in is our reading of the same picture |

### Missions

| # | Rule | What Gareth does | Evidence |
| --- | --- | --- | --- |
| **G28** | Which Twillwool Tower floor the two tower tiles of Newbie Bingo ask for | The same floor of the tower that is open: the first tower until 20 December 2022, the second one after that | The game's last data names only the second tower. Players [reached the tower from a bingo tile](https://krsw.5ch.io/test/read.cgi/gamesm/1651096645/62) on launch day, and [finished all the cards](https://krsw.5ch.io/test/read.cgi/gamesm/1653459466/569) in May 2022, when only the first tower existed. That the floor numbers were the same is our reading |
| **G29** | From when the login tiles of the bingo cards count | From the tile's release, whichever card you are on. Newbie Bingo's 14 and 30 days count every day you have logged in. An event's tiles count from the start of the event | On day 14 after launch, a player [already had the 30-day card](https://krsw.5ch.io/test/read.cgi/gamesm/1652095345/414), and on day 30 another [had finished every card](https://krsw.5ch.io/test/read.cgi/gamesm/1653459466/569). In June 2022 the 10-day tile was [in play on day 4 of its event](https://krsw.5ch.io/test/read.cgi/gamesm/1655726305/342), and [a login before the event opened](https://krsw.5ch.io/test/read.cgi/gamesm/1655587437/7) didn't count |

### Friends, invites and rankings

| # | Rule | What Gareth does | Evidence |
| --- | --- | --- | --- |
| **G18** | How many friend requests can wait at once | As many as your rank's friend limit, counted separately for sent and received requests: 10 at rank 1, up to 40 from rank 31. Further requests are refused | Request lists showing [8/25 at rank 16](https://youtu.be/W3Zwy_6b8y8?t=1605), [2/22 at rank 13](https://youtu.be/h0Fhn1ojWjw?t=2955) and [14/40 at rank 51](https://youtu.be/U9efo5rGD8A?t=2456), and [the refusal message](https://youtu.be/h0Fhn1ojWjw?t=2932) |
| **G19** | Players in the *Suggested* friends list | The 10 players with the highest rank, most recent login first. Your own rank doesn't matter | High-ranked players were suggested to players at [rank 1](https://youtu.be/MkU1CIM6d70?t=3970) (shown rank 23), [rank 3](https://youtu.be/CouN7JLUgn4?t=7881) (20 and 21), [rank 13](https://youtu.be/h0Fhn1ojWjw?t=2905) (21 and 22), [rank 16](https://youtu.be/W3Zwy_6b8y8?t=1655) (22 to 24) and [rank 51](https://youtu.be/U9efo5rGD8A?t=2456) (66 and 69). The original may have picked 10 from a larger group of top players. On launch day, [its list](https://youtu.be/4LLSAuLxbG0?t=11955) was mostly rank 1 players, which Gareth doesn't copy |
| **G21** | Format of invite codes | 16 lowercase letters and numbers. Gareth leaves out i, o, 0 and 1 because they are easy to misread. The original used them | [Two](https://krsw.5ch.io/test/read.cgi/gamesm/1661832085/527) [codes](https://www.reddit.com/comments/101gzup) that players shared |
| **G23** | Ranking order when scores are equal | The player who reached the score first is placed higher. If the times are equal too, the older account is placed higher; that second step is our choice | Players' reports from [three](https://krsw.5ch.io/test/read.cgi/gamesm/1658037624/599) [ranked](https://krsw.5ch.io/test/read.cgi/gamesm/1658464587/133) [events](https://krsw.5ch.io/test/read.cgi/gamesm/1659593183/213). Support [told one player otherwise](https://krsw.5ch.io/test/read.cgi/gamesm/1659593183/215), without explaining how ties worked |

## Differences not listed here

If Gareth differs from the original game in a way this page doesn't cover, please report it with the same
[evidence form](https://github.com/celophi/gareth/issues/new?template=evidence.yml). For a list of what works in Gareth
today, see [Status](status.md).
