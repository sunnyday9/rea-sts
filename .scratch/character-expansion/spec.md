# Complete researched character expansion

Status: ready-for-agent
Progress: in progress

The user explicitly selected complete character content from the researched
Slay the Spire 2 version, rather than smaller independently designed sets.
Pin coverage to the retained v0.111.0 snapshot (commit 41cef1ea). Add the Silent,
Regent, Necrobinder and Defect with their complete researched card pools,
generated cards, upgrades, character relics/potions and special mechanics.

Preserve the independent-engine requirement: authored code and artwork under
`standalone/`; no original engine, assemblies, resource packs, source files or
art are deployed. Research inventories and recovered-source citations stay in
`docs/research/` and evidence. Do not label unimplemented or unverified content
as complete. Character identity must survive saves, character pools must feed
rewards/shops/events correctly, and English/Simplified Chinese and all libraries
must cover the expansion. Preserve the player's existing expedition.

The current single-player game does not become a multiplayer implementation
merely because character research includes multiplayer-exclusive cards. Track
these separately and make availability explicit.
