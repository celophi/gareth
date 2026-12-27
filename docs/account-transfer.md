# Move one player to another Gareth server

Use the dashboard's account export and import to move a player's game progress without copying everyone on the source server. Both servers should run compatible Gareth builds and use the same supported game data. The player needs a patched client that connects to the destination server.

1. On the source server, open **Accounts**, choose the player, and download their account export. Keep this file private; it contains their roster, items, currencies, quest progress, and other save data.
2. On the destination server, have the player start the game with a client patched for that server. This registers a destination device account. Have them close the game, then find that account on the destination dashboard's **Accounts** page.
3. Export the destination account first if it has progress you might want to keep. Then open it, choose **Import**, select the source export, review the source and destination shown, and confirm the replacement.
4. Relaunch the game on the destination server and check the roster, inventory, and quest progress before retiring the source account. Exporting and importing do not delete the source player's save.

The destination server checks the file before it replaces anything. It refuses a file that was changed or damaged, that comes from a newer Gareth with data this one doesn't know, or that has something the game doesn't allow, such as an amount below zero or above the limit, or the same character twice. The error says why, and the destination player stays as it was. Files from an older Gareth keep working.

Import replaces only the selected destination player's save. It keeps the destination account's device identity and gives the imported save the destination user ID. The export has no device UUID, public key, private key, or server signing key. A player cannot sign in to another account merely by having its export file.

The file includes a checksum to catch accidental changes. Its source name and User ID are labels, not proof that a particular server issued it; an operator accepting a file from someone else should verify its origin separately.

Friendships, transfer codes, co-op rooms, source-server invitation and helper references, and an unfinished battle do not move. Server settings such as the game date also stay on their own server. The import clears these server-local references while keeping the player's core progress and inventory. Ranked event scores do move, so the player appears in the destination server's rankings with the scores they set on the source server.

The in-game **Data Transfer** moves a player between devices on one server. It does not move a save between Gareth servers. Likewise, [`dump` and `restore`](tools.md#dump) work on the *whole* database. Never share a whole-server dump with a player who only needs their own save.
