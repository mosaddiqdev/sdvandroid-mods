# Scythe Harvest 1.2.0

Hold any scythe and swing: every ripe crop in the swing is harvested, like wheat. Items drop on the ground and are
picked up as you walk over them. Tapping a ripe crop while holding a scythe also swings.

- Crops which regrow (strawberries, beans, ...) stay planted.
- Flowers are harvested too, so be careful around flowers you keep for honey.
- Picking by hand still works with anything else in your hand.
- Trees, bushes and wild forage on the ground are not changed.

## Replant with the seed in your hand

Hold seeds and tap a ripe crop: it is picked, and one of the held seeds is planted in the same spot.

- The seed must be able to grow there (season and place), otherwise it only harvests.
- Regrowing crops stay as they are. Garden pots are not replanted.
- Crops which need a scythe (like wheat) can't be picked with seeds in hand.

The scythe part uses the game's own scythe harvest, which the game normally allows only for the Iridium Scythe.

## Settings

Both features can be turned off separately in Generic Mod Config Menu (or `config.json`):
**Scythe harvests all crops** and **Replant with held seeds**. Both are on by default.
