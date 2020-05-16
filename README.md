# ServerNetwork

If you're here, you're part of the trusted group to work on this before its public release. Good job, I guess.

Here's a basic rundown of how this works to help you understand the absolute mess that is this repository.

## Structure
Currently, we rely on a client plugin to move players between servers.

### Client plugin
The client side plugin does some of the most important work. All of the magic happens in ChangeServerMessage.cs. The key is to change the value of MyMultiplayerBase.ServerId, and call MyMultiplayer.SendPlayerData.

Changing the server ID is how we redirect communicaion *from* the client to the new server. SendPlayerData simply tells the new server that the client is ready, and sets off some init logic in the server.

### Network
The network itself is a star architecture. We have one master server that coordinates the whole network, and is the ultimate authority on everything that happens. The master server is also the only entry point to the network. None of the node servers will accept a connection unless referred by the master server, and node severs do not appear in the Steam server lists.

Currently, most of the server-side code is a big mess that was an attempt to exactly copy a client's replicable state. I discovered that replicables have a separate NetID that is generated sequentially from 0, and cannot ever be duplicated on the same server. I wrote a whole bunch of code to intercept the NetID creation to tag each replicated entity with its server of origin, to prevent conflicts when moving replicables between servers.

So far, none of this has worked successfully. I can move a character between servers, but moving a grid causes severe desync issues that I haven't figured out yet.

## Test case
Plugin is hardcoded to use my SteamID and IP addresses in the UI because I'm lazy and not good at working with others. Feel free to change this.

My test case thus far has been to load an Easy Start scenario on the master server, and a Lone Survivor on the first node. When the character is seated in the Big Red ship, we hit the redirect button to transfer the client and the ship they're seated in to the new server. The logic here is split between ClientTransferMessage and ServerNetworkPlugin.PlayerJoined. The entry point is ClientTransferMessage.ctor.

# THE PLAN
Stage 1: Basic server linking with fixed clusters. This will be either large chunks of space dedicated to a single instance in a regular pattern, and/or planets getting their own dedicated shard. All done manually.

Stage 2: Semi-dynamic clustering. When you add a new node to the system, the master server will attempt to find a section of space containing a lot of entities or players, and will move that sector to a new shard. Still manual, but ez mode.

Stage 3: Fully dynamic clustering. All shards will profile themselves to find hotspots causing slowdown. Master server will re-partition the world among all available shards to spread load over the whole network. This will likely also include giving planets or planet/moon systems their own shard

Issues in the tracker currently relate to Stage 1.

If there are further questions, ping me in the discord and I'll update this doc as necessary.
