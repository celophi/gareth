# Design

These pages explain how Gareth works on the inside. They're for anyone who wants to change the code, or is just
curious how a dead game gets a server again. If you only want to run a server, the
[getting started guide](../getting-started.md) is what you want.

The diagrams are written in [Mermaid](https://mermaid.js.org/), so GitHub draws them for you, and they change with the
code like everything else.

- [Architecture](architecture.md): the big pieces, what runs where, and how the code is split up.
- [Where code goes](code.md): what goes in each project, and the patterns to follow.
- [Testing](testing.md): the kinds of tests, where yours goes, and the coverage check.
- [Requests](requests.md): what happens to every request the game sends, from the phone to the database and back.
- [Signing in](sign-in.md): how a phone gets an account, how every request is checked, and moving or deleting a player.
- [Data](data.md): what's stored in MongoDB, and how a player is put together.
- [Time](time.md): game days, the game date you can set back, and the other clocks Gareth keeps.

A few words used here have a specific meaning in Gareth, like *account number*, *user id* or *owned part*. The
[glossary](../glossary.md) has them all.
