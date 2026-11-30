# Third-party assets: credits and licenses

Everything under `Assets/ThirdParty/` is free to use in a commercial game. All of it is
**CC0 1.0** (public domain) except the fonts, which are **SIL Open Font License 1.1 (OFL)**.
None of these licenses requires attribution, but we credit the authors voluntarily.
Each pack folder keeps its original `License.txt` (Kenney, Quaternius) or `OFL.txt` (fonts).

Downloaded 2026-11-30. The license was checked on each source page before download.

## Included packs

| Folder | Pack | Author | Source | License |
|---|---|---|---|---|
| `Kenney/FurnitureKit` | Furniture Kit (FBX) | Kenney | https://kenney.nl/assets/furniture-kit | CC0 1.0 |
| `Kenney/FoodKit` | Food Kit (FBX + textures) | Kenney | https://kenney.nl/assets/food-kit | CC0 1.0 |
| `Kenney/SurvivalKit` | Survival Kit (FBX + textures) | Kenney | https://kenney.nl/assets/survival-kit | CC0 1.0 |
| `Kenney/CityKitSuburban` | City Kit (Suburban) (FBX + textures) | Kenney | https://kenney.nl/assets/city-kit-suburban | CC0 1.0 |
| `Kenney/CityKitCommercial` | City Kit (Commercial) (FBX + textures) | Kenney | https://kenney.nl/assets/city-kit-commercial | CC0 1.0 |
| `Kenney/CarKit` | Car Kit (FBX + textures) | Kenney | https://kenney.nl/assets/car-kit | CC0 1.0 |
| `Kenney/NatureKit` | Nature Kit (FBX) | Kenney | https://kenney.nl/assets/nature-kit | CC0 1.0 |
| `Kenney/ParticlePack` | Particle Pack (transparent PNGs) | Kenney | https://kenney.nl/assets/particle-pack | CC0 1.0 |
| `Kenney/UIPack` | UI Pack (default-size PNGs) | Kenney | https://kenney.nl/assets/ui-pack | CC0 1.0 |
| `Kenney/InterfaceSounds` | Interface Sounds (OGG) | Kenney | https://kenney.nl/assets/interface-sounds | CC0 1.0 |
| `Kenney/ImpactSounds` | Impact Sounds (OGG) | Kenney | https://kenney.nl/assets/impact-sounds | CC0 1.0 |
| `Kenney/RPGAudio` | RPG Audio (OGG) | Kenney | https://kenney.nl/assets/rpg-audio | CC0 1.0 |
| `Quaternius/Cars` | Realistic Car Pack, Nov 2018 (FBX) | Quaternius | https://quaternius.itch.io/lowpoly-cars | CC0 1.0 |
| `Quaternius/UniversalBaseCharacters` | Universal Base Characters, Standard (Unity FBX + textures) | Quaternius | https://quaternius.itch.io/universal-base-characters | CC0 1.0 |
| `Quaternius/UniversalAnimationLibrary` | Universal Animation Library, Standard (Unity FBX) | Quaternius | https://quaternius.itch.io/universal-animation-library | CC0 1.0 |
| `PolyHaven/HDRI` | HDRIs, 2k: venice_sunset, abandoned_slipway, rooftop_night | Poly Haven | https://polyhaven.com/hdris (license: https://polyhaven.com/license) | CC0 1.0 |
| `PolyHaven/Textures` | 10 textures, 1k (diffuse, OpenGL normal, roughness): rusty_metal_02, rusty_painted_metal, corrugated_iron, painted_plaster_wall, cobblestone_floor_04, brown_mud_dry, forest_ground_04, weathered_brown_planks, hessian_230, red_brick | Poly Haven | https://polyhaven.com/textures | CC0 1.0 |
| `ambientCG/Materials` | 8 materials, 1K (Color, NormalGL, Roughness): Rust009, PaintedMetal006, Plaster001, PaintedPlaster017, Fabric086, Planks037A, PavingStones128, Ground110 | ambientCG (Lennart Demes) | https://ambientcg.com | CC0 1.0 |
| `ambientCG/Decals` | 3 decals, 1K (Color, NormalGL, Roughness, Opacity where the pack has it): Leaking012A, Leaking019C, AsphaltDamage001 | ambientCG (Lennart Demes) | https://ambientcg.com | CC0 1.0 |
| `Fonts/ruslandisplay` | Ruslan Display | Oleg Snarsky, Denis Masharov, Vladimir Rabdu | https://github.com/google/fonts/tree/main/ofl/ruslandisplay | SIL OFL 1.1 |
| `Fonts/alfaslabone` | Alfa Slab One | The Alfa Slab One Project Authors (JM Solé) | https://github.com/google/fonts/tree/main/ofl/alfaslabone | SIL OFL 1.1 |
| `Fonts/rye` | Rye | Sorkin Type Co | https://github.com/google/fonts/tree/main/ofl/rye | SIL OFL 1.1 |
| `Fonts/sancreek` | Sancreek | The Sancreek Project Authors | https://github.com/google/fonts/tree/main/ofl/sancreek | SIL OFL 1.1 |
| `Fonts/oswald` | Oswald (variable) | The Oswald Project Authors | https://github.com/google/fonts/tree/main/ofl/oswald | SIL OFL 1.1 |
| `Fonts/ibmplexsans` | IBM Plex Sans + Italic (variable) | IBM Corp. | https://github.com/google/fonts/tree/main/ofl/ibmplexsans | SIL OFL 1.1 |

The variable fonts were renamed to drop brackets from the file names
(`Oswald[wght].ttf` became `Oswald-Variable.ttf`, `IBMPlexSans[wdth,wght].ttf` became
`IBMPlexSans-Variable.ttf`, and the italic likewise). OFL allows this; the font names inside the files are unchanged.

## Kept out of the repo

To keep the repo small, only a curated subset is committed. The full downloads (about
590 MB) stay in `GratisAssets/` on Peter's PC. Left out:

- **Quaternius Medieval Village MegaKit** (Standard, about 83 MB as FBX + textures) and
  **Stylized Nature MegaKit** (Standard, about 48 MB): dropped because they were the
  largest kits and the repo had to stay under about 200 MB. Add them later if needed.
- All GLB, glTF, OBJ, DAE, STL and Blend files, previews, and Kenney's isometric/side renders.
- The Kenney UI Pack's double-size PNGs, SVGs, font and sounds; the Particle Pack's
  black-background and rotated PNGs and its Unity sample package.
- The Quaternius Universal Animation Library's GLB files and setup images, and the
  Unreal/Godot variants of the Universal Base Characters.
- Poly Haven: the other 4 HDRIs (kiara_1_dawn, the_sky_is_on_fire, urban_street_01,
  dikhololo_night) and the ARM, AO and displacement maps of the textures.
- ambientCG: DirectX normals, displacement, AO and metalness maps, and the
  Blender/MaterialX/USD/Godot files.

## Not downloaded

- **Quaternius Ultimate Modular Men, Ultimate Modular Women, Ultimate Furniture, Ultimate
  Home Interior and Ultimate Food** (all CC0) are only hosted on Quaternius' Google Drive,
  which answered "Quota exceeded" on 2026-11-30. They can be tried again later.
- Quaternius Pro/Source versions are paid and were skipped.
- Freesound needs a login to download, so no sounds came from there.
