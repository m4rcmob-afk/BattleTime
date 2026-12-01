# Contraguardia carmesí y anillo real

La contraguardia de la fase de furia conserva únicamente el escudo direccional. Usa veinte proyectiles propios con cuatro siluetas (aguja carmesí, gancho dorado, filo dentado y esquirla cian) y ocho rutas: entradas de 0,56–1,08 segundos, reversos, dos y tres cambios de dirección, rodeos, frenadas falsas y aceleraciones. La aguja normal pasó de 0,48 a 0,56 segundos de vuelo (aproximadamente 14 % menos de velocidad); los tiempos de las fintas se conservan. Las llegadas se separan 0,35 segundos, con un breve margen adicional entre grupos de cinco. Los cambios terminan antes de la aproximación final; una marca dorada indica el lado definitivo. Los proyectiles se resuelven contra el escudo al llegar, sin aplicar colisión al atravesar otros puntos de su ruta.

Se conserva la espiral rotatoria anterior y se añade un ataque independiente inspirado en el [video de referencia](https://www.youtube.com/shorts/PgI16YO8Yeg): veinte cabezas forman un anillo y realizan dos barridos secuenciales, cuarenta descargas en total. Cada cabeza carga, abre la mandíbula, dispara con retroceso y la cierra. Los rayos atravesan el centro y continúan hacia el lado opuesto. El núcleo blanco se ensancha al salir de la boca, pulsa y se contrae; su borde luminoso no se utiliza íntegramente como colisión. El segundo barrido puede invertir el orden según la ronda. Se deja terminar la última contracción antes de devolver el turno.

## Movimiento

El modo de escudo de la furia tiene prioridad sobre las banderas del especial anterior. Al comenzar los blasters o el anillo se limpia el estado anterior y la captura de arrastre. ReadShieldInput no puede recentrar el alma fuera de la guardia. El movimiento de teclado y la prueba usan el mismo método MoveSoul; los límites se calculan respecto a la arena. Las pruebas comprueban desplazamiento real después de guardia hacia espiral, anillo y ataque normal, incluyendo banderas antiguas activadas deliberadamente.

## Recursos nuevos

- Assets/Resources/Combat/Marco_FuryGuard_v1.png: 4 × 4, cuatro tipos con cuatro fotogramas cada uno
- Assets/Resources/Combat/Marco_RoyalBlaster_v1.png: 4 × 4, reposo/carga, apertura, disparo y cierre
- Assets/Scripts/UI/RoyalBeamGraphic.cs: malla animada del rayo con núcleo y resplandor

Se generaron los dos atlas con la herramienta integrada image_gen y fondo transparente. Los atlas y ataques anteriores se conservan. Los blasters nuevos se usan en la furia; los otros jefes mantienen sus modelos.

## Prompts utilizados

### Blaster

Production sprite animation atlas for BattleTime royal fury blaster, handcrafted crisp pixel art. EXACT 4 columns by 4 rows, 16 equally sized square cells, 1024x1024, genuinely transparent background, no labels or grid. Same single SIDE-VIEW beast-skull-shaped magical cannon facing RIGHT in every cell, same center pivot and scale, generous padding. Original menacing ivory and dark iron dragon/wolf skull mask, gold royal trim, tiny crimson rune on brow, bright cyan eye and red-orange energy inside mouth. Not a mechanical gun barrel. Small readable sprite in restrained retro bullet-hell aesthetic, flat limited palette, no smoky bloom. Row 1 frames0-3: dormant jaw closed, eye lights up and charges. Row2 frames4-7: lower jaw opens step by step from slightly open to wide, upper skull stable. Row3 frames8-11: mouth wide, firing posture, distinct bright mouth-core pulses and small controlled recoil poses. Row4 frames12-15: energy fades and jaw closes smoothly back to dormant. Do NOT draw any external beam. Each frame one coherent skull with exactly one upper skull and one lower jaw, no extra skulls, no trails, no particles outside cell. Silhouette consistent across all frames.

### Proyectiles

Production gameplay projectile sprite atlas for BattleTime Marco fury directional shield encounter. EXACT uniform 4 columns by 4 rows, 16 square cells, transparent background, 1024x1024, no labels, no grid lines. Crisp handcrafted low-resolution pixel art, limited flat colors dark outline with red orange gold cream and cyan highlights, no soft bloom or filigree. Four separate original projectile types, all facing RIGHT and centered with consistent scale and generous padding. Row1 four looping frames: thin crimson royal needle, arrow-shaped sharp spearhead with molten orange core, short jagged flame tail, very readable fast dart. Row2 four looping frames: GOLDEN double-hook curved dagger, two clear hooked fins and bright solid arrow tip, suitable for multiple direction feints. Row3 four looping frames: serrated royal flame blade, thick ivory center edged with crimson sawtooth flames, dark red hilt, angular silhouette. Row4 four looping frames: cyan-white crystal shard wrapped in a small red lightning fork, asymmetrical spear tip with a short two-pronged tail, suitable for sudden acceleration. Each frame ONE intact projectile, no circles, no background, no stars, no extra detached particles, no text. Polished restrained retro RPG combat art, distinct silhouettes and clear central core, minimal silhouette fluctuation in each loop.

