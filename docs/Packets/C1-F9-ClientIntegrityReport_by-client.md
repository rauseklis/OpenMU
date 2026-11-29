# C1 F9 - ClientIntegrityReport (by client)

## Is sent when

The client has started and the player logged in. It tells which build it is and a fingerprint of its program files.

## Causes the following actions on the server side

The server records the report for the session. Nothing changes in the game.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   51   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF9  | Packet header - packet type identifier |
| 3 | 16 | Binary |  | Build |
| 19 | 32 | Binary |  | ProgramHash |