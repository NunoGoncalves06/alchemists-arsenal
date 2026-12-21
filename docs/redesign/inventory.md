# The library: what every item became

104 items: 72 replaced, 26 hand-made, 4 unchanged, 2 not shown.

Hand-made is 25% of the list (the goal was 10%): S07, S08, S09, S13, S17, S18, S19, S21, S24, S28, I06, I10, I13, I14, P03, P04, G02, G04, F01, F04, F05, U08, U09, U11, U12, U14. Most are liquids, glows and marks that must fit a collider or a level exactly; the press, the seeds, the leaves and the muster scroll were modelled here because no pack has them.

Replaced means the picture comes from the packs in [credits.md](credits.md). Some replaced items still have small drawn parts, named in the last column.

## Shop and benches

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| S01 | Back wall (room_0-6) | every bench, Counter | replaced | one long room built from Wall_* and Roof models (Village); each bench shows its own stretch of it |
| S02 | Bench shelf (plank) | Steep, Kiln, Prep, Bottling, Delivery | replaced | Table_Large.fbx |
| S03 | Wall shelves (prop_shelf0-2) | behind benches | replaced | Bookcase_2, Shelf_Simple, Shelf_Small_Bottles in the room render |
| S04 | Candles and their glow (prop_candle, prop_candle_glow) | behind benches | replaced | Chandelier_2, CandleStick_Stand, Candle_2 (Props) |
| S05 | Hanging herbs (prop_herbs0-2) | behind benches | replaced | tied bunches modelled for the rack (hand-made, rendered) |
| S06 | Cauldron, iron and copper (pot_back, pot_front, _copper) | Cauldron | replaced | Cauldron.fbx, standing on its legs in the hearth |
| S07 | Brew surface, 5 elements (liquid_*) | Cauldron | hand-made | drawn ellipse |
| S08 | Stir swirl (swirl) | Cauldron | hand-made | drawn |
| S09 | Stir arrow (turn_arrow) | Cauldron | hand-made | drawn |
| S10 | Fire under the pot (flame_soft, flame_sharp) | Cauldron | replaced | flame sequences by Thomas Iché (Unity), glow and embers drawn |
| S11 | Spoon (spoon) | Cauldron | replaced | Table_Spoon.fbx |
| S12 | Tub (tub_back, tub_front); the stone mortar stays only as a fallback | Prep | replaced | Bucket_Wooden_1 (Props), cut at its rim so leaves fall inside |
| S13 | Pestle, stone and brass (pestle, _brass) | Prep | hand-made | shaped here, wood from the Village textures; stands in a crock |
| S14 | Drying rack (drying_rack) | Prep | replaced | Peg_Rack (Props) |
| S15 | Mechanical Pestle: frame, ram, arm (crusher_*) | Prep upgrade | replaced | oak beams (Village), Shield_Wooden (Props), metal bands drawn; the ram is the stone pestle's head on an iron rod |
| S16 | Bottling flask (bottle_*) | Bottling | replaced | Potion_1, Vase_4, SmallBottle, Potion_4 (Props) in metal, one for each fighter |
| S17 | Liquid in the flask, 33 levels (flask_liquid_*) | Bottling | hand-made | drawn fill, seen through the X-ray or the slot |
| S18 | Fill marks (flask_marks_*) | Bottling | hand-made | drawn ticks on the X-ray plate and beside the slot |
| S19 | Screw press: frame, pulp, staves, screw in 8 turns (press_*) | Bottling | hand-made | modelled here (oak, iron bands, copper pan, steel screw) and rendered; the pulp holds the dried leaves of I14 |
| S20 | Cork and dish (cork_*, cork_dish) | Bottling | replaced | each flask's own stopper (Props) |
| S21 | Self-turning Screw (press_screw_brass_*) | Bottling upgrade | hand-made | the press's screw in brass |
| S22 | Label tags and rail (label_tag_*, tag_rail) | Bottling | replaced | the paper and the element marks of this look, cut to a tag |
| S23 | Clockwork Stirrer gantry, gear, paddle (clock_*) | Cauldron upgrade | replaced | oak beams (Village), Shield_Wooden, Chandelier rim, Table_Spoon (Props) |
| S24 | Measuring stick: stick, notches, knob, blade (gauge_*) | all benches | hand-made | wood from the pack, marks drawn |
| S25 | Counter bell (bell) | Counter preview | not shown | made from Chalice, the game never draws it |
| S26 | Shop cat (cat) | shop | not shown | made from Rat, the game never draws it |
| S27 | Coin (coin) | everywhere | replaced | Coin.fbx |
| S28 | X-ray plate and sight-line slot (bottle_xray_*, sight_*) | Bottling | hand-made | drawn over the pack's flasks |
| S29 | Hearth and work tables (bench_*) | Cauldron, all benches | replaced | Table_Large (Props), stone from Village |

## Ingredients and malt

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| I01 | Herb, Nature | Prep, Evening | replaced | Fern_1.fbx |
| I02 | Herb, Fire | Prep, Evening | replaced | Flower_3_Group.fbx, tinted |
| I03 | Herb, Water | Prep, Evening | replaced | Clover_2.fbx, tinted |
| I04 | Herb, Poison | Prep, Evening | replaced | Mushroom_Common.fbx |
| I05 | Herb, Arcane | Prep, Evening | replaced | Plant_7_Big.fbx, tinted |
| I06 | Seeds, one per element, in four sprouting stages (seed_*); husks (malt_grain_*) | Steep, Kiln, Prep | hand-made | each seed modelled here and rendered, with its root and the plant's first leaves |
| I07 | Sack and peg (malt_sack*) | Steep, Kiln | replaced | Bag and Peg_Rack (Props), hung from a peg |
| I08 | Grain crate (malt_crate) | Kiln, Prep | replaced | FarmCrate_Empty (Props) with Plant_1 (Nature) growing in three stages |
| I09 | Steeping tub, vat, lid (malt_jar_*) | Steep | replaced | Jar by CreativeTrio; lid from Barrel (Props) |
| I10 | Water in the tub, 23 levels (malt_jar_water_*) | Steep | hand-made | drawn fill |
| I11 | Kiln conveyor, 4 frames (kiln_conveyor_*) | Kiln | replaced | rack, gate, chain belt and hatch (hand-made, rendered) |
| I12 | Kiln, and with draught (malt_kiln*) | Kiln | replaced | Prop_Chimney2, plaster and brick (Village), dial drawn |
| I13 | Firewood, one log to a full pile (malt_log*, fire_logs_*) | Kiln | hand-made | shaped here, bark from the Nature textures |
| I14 | Leaves, fresh and dried, one shape per element (leaf_*); the older malt_leaf_* stay as a fallback | Kiln, Prep | hand-made | leaf blades modelled here and rendered |
| I15 | Crushed leaves (mash_*) | Prep | replaced | pack leaves, cut small |

## Potions and elements

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| P01 | Finished flask, 5 elements (flask_*), also the thrown bomb | Bottling, fights, HUD | replaced | Potion_1, Potion_2, Potion_4, Bottle_1, Vase_4 |
| P02 | Element mark, Nature (ei_nature) | all screens | replaced | Leaves.png (Nature) |
| P03 | Element mark, Fire (ei_fire) | all screens | hand-made | drawn flame |
| P04 | Element mark, Water (ei_water) | all screens | hand-made | drawn drop |
| P05 | Element mark, Poison (ei_poison) | all screens | replaced | Skeleton.fbx skull |
| P06 | Element mark, Arcane (ei_arcane) | all screens | replaced | Flowers.png violet |

## Fighters and customers

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| C01 | Rookie (rookie) | fight, HUD, Counter | replaced | Male body and outfit (Outfits), head and hair (Base Characters), walk and throw (Animation Library) |
| C02 | Herbalist (fighter_herbalist) | fight, HUD | replaced | Female body and outfit (Outfits), head and hair (Base Characters), walk and throw (Animation Library) |
| C03 | Merchant (fighter_merchant) | fight, HUD | replaced | Male body and outfit (Outfits), head and hair (Base Characters), walk and throw (Animation Library) |
| C04 | Envoy (fighter_envoy) | fight, HUD | replaced | Male body and outfit (Outfits), head and hair (Base Characters), walk and throw (Animation Library) |
| C05 | Counter portraits (buyer_*) | Counter, party | replaced | same models, closer |
| C06 | Health bars over heads | fight | unchanged | plain bar, look's own colours |

## Monsters

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| M01 | Treant family, 5 elements (m_treant*) | Woods, Cinder, Swamp | replaced | TwistedTree_5.fbx, eyes added |
| M02 | Ember family (m_ember*) | Cinder | replaced | Dragon.fbx |
| M03 | Frost family (m_frost*) | Frost | replaced | Skeleton.fbx, tinted |
| M04 | Mire family (m_mire*) | Swamp | replaced | Frog.fbx |
| M05 | Acolyte family (m_acolyte*) | Coven's Peak | replaced | Female_Ranger.fbx, violet |

## Guardians

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| G01 | Woodwose, 8 parts with frost and swamp versions (w_*) | end of Woods, Frost, Swamp | replaced | Rock_Medium_1 in tree bark, TwistedTree and DeadTree branches, Bush_Common (Nature) |
| G02 | Guardian glows (g_*) | guardians | hand-made | drawn |
| G03 | Matriarch Ysolde, 11 parts (m_robe, m_head, m_crown ...) | end of the Peak | replaced | Banner_2_Cloth (Props), Female_Ranger hood, Skeleton, CandleStick_Triple, sigils drawn |
| G04 | Guardian shadow, bar, ward (boss_shadow, boss_ward) | guardians | hand-made | drawn ring and shadow |

## Effects and danger marks

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| F01 | Guardian's thrown shot | guardians | hand-made | drawn orb, thorn from the oak beam |
| F02 | Danger disc and ring (boss_disc, boss_ring) | guardians | unchanged | same shape and size, kept readable |
| F03 | Bog pools | Swamp road | replaced | in the Swamp road |
| F04 | Glow dot (fx_glow) | all bursts | hand-made | soft dot |
| F05 | Smoke puff (fx_puff) | Cauldron, Kiln | hand-made | soft puff |
| F06 | Light pools on the ground | fight, benches | unchanged | code disc |
| F07 | Damage numbers | fight | replaced | look's font |

## Roads and scenes

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| B01 | Whispering Woods | road 1 | replaced | CommonTree_1-2, Pine_1-2, Fern_1, Grass, RockPath_Round |
| B02 | Cinder Peaks | road 2 | replaced | DeadTree_1-3, Rock_Medium_1-3, RockPath_Square |
| B03 | Frostbite Caverns | road 3 | replaced | Pine_1-2, Rock_Medium, snow made by white tint |
| B04 | Venom Swamp | road 4 | replaced | Mushroom_Common, Fern_1, DeadTree, pools from Rock_Medium_2 |
| B05 | The Coven's Peak | road 5 | replaced | Prop_MetalFence_Ornament, CandleStick_Stand, DeadTree |
| B06 | Title picture | title | replaced | shop scene from both MegaKits |
| B07 | Shop at night, dawn, bed, bed awake (st_shop_*, st_bed*) | story | replaced | rooms built from Village walls, Bed_Twin1, Bookcase, Barrel (Props) |
| B08 | Woods, peak, summit (st_woods, st_peak, st_summit) | story | replaced | CommonTree, Pine, Fern (Nature), Prop_MetalFence, CandleStick_Stand; sky drawn |
| B09 | Doorway (st_doorway) | story | replaced | Door and brick walls (Village), TwistedTree (Nature) |

## Story people

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| T01 | Nell, with the flask and pouring (who_nell*) | story, diary | replaced | Female_Peasant (Outfits), head and hair (Base Characters) |
| T02 | Tam, asleep and awake (who_tam*) | story | replaced | Male_Peasant (Outfits) at child size, head and hair (Base Characters) |
| T03 | Sister Veil (who_veil) | story | replaced | Female_Ranger (Outfits), hooded |
| T04 | Kettle and glow (st_kettle*) | story | replaced | Cauldron (Props) on a chain in the hearth; runes drawn |
| T05 | Ysolde (who_ysolde) | story | replaced | Female_Ranger (Outfits), white hair (Base Characters) |

## Interface materials

| Id | Item | Where | Now | Made from |
|---|---|---|---|---|
| U01 | Panel frame | every screen | replaced | wood and iron textures (Village, Props) |
| U02 | Paper | notes, reports | replaced | T_Plaster_BaseColor.png |
| U03 | Main button | every screen | replaced | oak trim, red tint |
| U04 | Row and quiet button | every screen | replaced | oak trim, dark |
| U05 | Picked item | tabs, speed | replaced | oak trim, light; Banner_1_Cloth |
| U06 | Bench marks, 7 benches | bench menu | replaced | Scroll_1, Bucket_Wooden_1, Prop_Chimney2, Pot_1, Cauldron, Potion_1, Crate_Wooden |
| U07 | Title menu marks (New game, Settings, Credits, Quit, Flame) | title | replaced | Book_7, Key_Gold, Scroll_2, Lantern_Wall |
| U08 | Star (star) | report | hand-made | drawn |
| U09 | Lock (lock) | locked benches, roads | hand-made | drawn padlock |
| U10 | Logo crest (logo) | start-up | replaced | Cauldron (Props) |
| U11 | Tutorial tail (pointer_arrow) | tutorial | hand-made | drawn |
| U12 | Meters and day clock | every screen | hand-made | flat bar, flame on top |
| U13 | Upgrade pictures (ShopPreview; up_heavy, up_temper, up_vials, up_band) | Evening | replaced | the same bench pieces; the road kit from the game's own flasks (Potion_2, Potion_4, Potion_1, Bottle_1), a brass cage, and a hide belt |
| U14 | Muster scroll: parchment, oval frame, breastplate, bar, wax seal, ribbon (muster_*) | Evening, party | hand-made | modelled here and rendered |
| U14 | Mouse pointer | everywhere | unchanged | system arrow |
| N01 | Heading font (was Grenze Gotisch) | titles | replaced | Vollkorn SC, OFL |
| N02 | Text font (was Jersey 15) | all text | replaced | Bitter, OFL |
| N03 | Interface palette | all | replaced | from the pack's textures |
