# C1 F5 02 - EventListEntry (by server)

## Is sent when

When the player enters the world and then periodically, so the client's event window stays up to date. One message is sent for each event which has start times.

## Causes the following actions on the client side

The client adds the event to its event window, showing the time until its next start and whether it's active now.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   48   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF5  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x02  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | Index; The index of this event within the list, starting at 0. |
| 5 | 1 | Byte |  | Count; The total number of events, so the client knows when it received all of them. |
| 6 | 1 | Boolean |  | IsActive; A value indicating whether the event runs right now. |
| 8 | 4 | IntegerLittleEndian |  | SecondsToNextStart; The number of seconds until the next start; 0 when the event is active now. |
| 12 | 32 | String |  | Name; The display name of the event. |
| 44 | 4 | IntegerLittleEndian |  | ServerSecondsOfDay; The time of day on the server, in seconds, so the client can show the server clock. |