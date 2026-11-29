# Mecha-Stone Golem [FREE]

- Autor: Kronovi- / darkpixel-kronovi
- Fuente: https://darkpixel-kronovi.itch.io/mecha-golem-free
- Local: `Assets/Mecha-stone Golem 0.1.zip` + carpeta extraída `Assets/Mecha-stone Golem 0.1/`.

## Términos publicados (verificado 2026-11-28)

- Uso comercial y no comercial permitido.
- Edición de los sprites permitida.
- "Reselling and redistributing this asset pack is prohibited."
- No hay licencia SPDX declarada.
- Crédito recomendado (opcional): `Boss: Mecha-Stone Golem [FREE] by Kronovi- (https://darkpixel-kronovi.itch.io/mecha-golem-free)`.

## Import en Unity

| Archivo | Modo | Slices | Celda | PPU |
| --- | --- | ---: | --- | ---: |
| `PNG sheet/Character_sheet.png` (1000x1000) | Multiple | 67 | 100x100 | 100 |
| `weapon PNG/Laser_sheet.png` (300x1500) | Multiple | 14 | 300x100 | 100 |
| `weapon PNG/arm_projectile.png` (100x100) | Single | 1 | 100x100 | 100 |
| `weapon PNG/arm_projectile_glowing.png` (300x300) | Multiple | 6 | 100x100 | 100 |

Ajustes comunes: Point / Uncompressed / mipmaps off / `alphaIsTransparency` on.

Herramientas: `Tools > Null Sector > Import Mecha-Stone Golem` y `Tools > Null Sector > Validate Mecha-Stone Golem Import`.

## Animaciones

Generación: `Tools > Null Sector > Build Mecha-Stone Golem Animations`. Validación: `Tools > Null Sector > Validate Mecha-Stone Golem Animations`.

| Tag ASE | Clip | Frames | FPS | Loop? |
| --- | --- | ---: | ---: | --- |
| idle | `Golem_Idle.anim` | 4 | 8 | Sí |
| glow | `Golem_Glow.anim` | 8 | 10 | Sí (telegraph) |
| shoot | `Golem_Shoot.anim` | 9 | 12 | No (`Once`) |
| immune | `Golem_Immune.anim` | 8 | 10 | No (`Once`) |
| melee | `Golem_Melee.anim` | 7 | 14 | No (`Once`) |
| laser_cast | `Golem_LaserCast.anim` | 7 | 10 | No (`Once`) |
| `sheild_cast` | `Golem_ShieldCast.anim` | 10 | 10 | No (`Once`) |
| death (ping-pong) | `Golem_Death.anim` + `Golem_Appear.anim` | 14 + 14 | 12 | Death `ClampForever` / Appear `Once` |
| laser_beam | `Golem_LaserBeam.anim` | 14 | 12 | Sí |
| arm_glow | `Golem_ArmGlow.anim` | 6 | 12 | Sí |

El keyframe extra de hold al final de cada curva no cuenta como frame de animación.
