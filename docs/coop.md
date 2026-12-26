# Setting up co-op

Co-op battles don't run through Gareth. The game sends the fight itself through Photon, a game networking service.
Gareth only keeps the rooms: the room number, who's hosting, who's in, and the rewards at the end.

So co-op needs a Photon app of your own. It's free for small groups. Without one, co-op is off, and everything else
still works, including playing the co-op events' quests solo.

## 1. Make a Photon app

1. Sign up at [photonengine.com](https://www.photonengine.com) and open the dashboard.
2. Create a new app. Pick **PUN** as its type, since that's what the game uses. Give it any name.
3. Copy its **App ID**. It looks like `00000000-1111-2222-3333-444444444444`.

The free plan lets 20 players play at once. A co-op room holds up to 3, so that's about six full rooms.

## 2. Keep it to one region

Photon has servers all over the world, and the game picks the one with the best ping. Two players far apart can end
up on different ones, and then they can't see each other's room.

In the app's properties, find **Regions Filter**, and allow only the region closest to your players, such as `us` for
the USA (East). Then everyone ends up in the same place.

## 3. Give Gareth the App ID

Add a line to `.env`, next to `compose.yaml`:

```
GARETH_PHOTON_APP_ID=00000000-1111-2222-3333-444444444444
```

Then run [`start`](tools.md#start) again. If the App ID isn't one, the server won't start, and its log says which
setting to fix.

To turn co-op off again, empty the line and run `start`. Creating a room then shows an error and goes back to the
title screen.

## Leave sign-in off

Photon can ask a server to check each player before they connect. Leave that off. The game never sends Photon any
sign-in details, so turning it on locks every player out.

That also means anyone with your App ID can use your app's 20 places. The server sends the App ID to every phone that
opens or joins a room, so treat it as public. If strangers fill your places, make a new app and swap the ID.

## How rooms work

- The host picks a quest and opens a room. The room gets an 8-digit number to share.
- Rooms that don't need the number show up in everyone's *Room List*. Rooms that do, and full rooms, don't.
- While the room is open, the host's game checks in every 10 seconds. If it goes quiet for a minute, the room drops out
  of the list and can't be joined.
- The host can remove a player, and that player can't come back to the room.
- If the host leaves, the game hands the room to a player still in it, who becomes the host.
- Opening a new room closes the host's old one. Rooms are deleted a day after their last check-in.
- At the end each player gets their own rewards, as in solo play, and sees the others on the results screen.
- After a battle everyone goes back to the room, and the host can start another round.
- Full auto needs *Auto Play* turned on in the room's requirements. Without it you only get semi auto, which won't
  attack for you.
