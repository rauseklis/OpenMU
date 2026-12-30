# C1 F5 02 - EventListRequest (by client)

## Is sent when

A client which has an event window requests the list of the running and upcoming timed events. It's sent when the window is opened and refreshed periodically while it's open.

## Causes the following actions on the server side

The server sends an EventListEntry message for each timed event which has start times.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   4   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF5  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x02  | Packet header - sub packet type identifier |