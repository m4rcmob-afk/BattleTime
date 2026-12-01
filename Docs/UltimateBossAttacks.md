# Especiales propios y dificultad de supervivientes

Implementación en Unity. Se mantienen los sprites normales y los especiales existentes.

## Jheremy: Tormenta del caos

Órbitas de estrellas con una abertura, lluvia de cometas con dos carriles libres y cuchillas cruzadas. Atlas independiente: `Assets/Resources/Combat/Jheremy_Ultimate_v1.png` (4×4, cuatro efectos de cuatro fotogramas). El brillo no cuenta como colisión.

## Steven: Ruptura de marioneta

Núcleos que avanzan, se detienen para anunciar el disparo y se fragmentan en tres virotes; cortes verticales anunciados con 0,85 segundos; cierre con dos ciclos completos de cañones. Atlas: `Assets/Resources/Combat/Steven_Ultimate_v1.png` (4×4). Los cañones normales continúan alternándose con este especial.

## Círculos funcionales y coordinación

Los círculos decorativos se retiraron. Los de Jheremy ahora marcan el lugar de un impacto: tras 0,8 segundos cae un meteorito durante 0,55 segundos y se fragmenta en estrellas, dejando una abertura hacia el alma. Se marcan de uno a tres impactos según el nivel de furia.

La mira de Steven sigue al alma durante 0,8 segundos, cambia a dorado al fijarse y dispara a los 1,15 segundos. El virote usa una trayectoria recta hacia esa posición, sin perseguir al jugador una vez disparado. El círculo desaparece tras cumplir su función.

Durante ambos especiales los otros jefes vivos programan salvas propias cada 3,4 segundos, desfasadas entre sí. Se usan los modelos originales, avisos previos y animaciones de cada atacante. No se programan apoyos de jefes derrotados.

## Sonidos de daño

- `undertale-damage-taken.mp3` se importa como `Assets/Resources/Audio/PlayerDamage.mp3` y suena al recibir daño el jugador.
- `undertale-taking-damage.mp3` se importa como `Assets/Resources/Audio/BossDamage.mp3` y suena cuando un ataque daña a un jefe.
- Ambos golpes usan un canal independiente al 85 % y prioridad 64; los efectos de proyectiles mantienen su volumen anterior.

## Nuevos ataques de Marco

Tenaza real: ondas desde los dos extremos, con un corredor móvil entre sus trayectorias. Cerco del trono: dos paredes convergentes y ondas descendentes en los laterales, con aviso de 0,9 segundos y un corredor central de al menos 180 unidades. El desplazamiento de las paredes no se acelera con furia para conservar ese espacio. Ambos reutilizan los sprites originales y se incluyen en las rotaciones normales y de superviviente. El repertorio completo contiene veinte familias.

Los clips importados no se destruyen al reiniciar la pelea; solo se liberan los sonidos procedurales de respaldo.

## Marco

Mantiene guardia direccional y pilares en rondas alternas, con su animación propia de mando.

## Supervivientes

Con dos jefes se programan cinco salvas de cada superviviente; con uno, siete salvas de su propio repertorio. La presión sube al perder compañeros y con las rondas, con multiplicador de velocidad máximo 1,5. No se aumenta daño ni colisión. Los efectos nuevos no superan 64 proyectiles activos. La guardia conserva margen entre llegadas y las señales no se acortan bruscamente.

Las pruebas comprueban seis rondas y cada uno de los tres jefes en solitario: los especiales terminan, limpian proyectiles y devuelven el control. La dificultad práctica requiere sesiones de juego.

## Generación de los spritesheets

Herramienta integrada image_gen; prompts usados:

### Jheremy

Production sprite atlas for Jheremy special attack in BattleTime. Strict 4 columns x 4 rows uniform square cells,16 frames. Row1 four frames of a small red/cyan crescent throwing blade pointing right. Row2 four frames of a golden five-point magical star rotating slightly. Row3 four frames of a cyan comet pointing down with red tail. Row4 four frames of a compact red/cyan circular casting sigil. Restrained low-resolution pixel art, hand drawn iconic silhouette, at most eight flat colors per effect, dark pixel outlines, minimal ornament. No bloom, gradients, scenery, text, grid lines or smoke. Fully transparent alpha background, opaque sprite cores, generous transparent padding. Each row a four-frame looping effect with constant scale and center anchor, original fantasy RPG effects easily readable at 32 screen pixels.

### Steven

Production sprite atlas for Steven special attack in BattleTime. Strict 4 columns x 4 rows uniform square cells,16 frames. Row1 four frames of a small dark diamond with cyan core and magenta corners. Row2 four frames of a cyan crossbow bolt pointing right with two taut thin white strings attached. Row3 four frames of a vertical purple rift slash. Row4 four frames of a compact mechanical cyan-magenta summoning core. Restrained low-resolution pixel art, hand drawn iconic silhouette, at most eight flat colors per effect, dark pixel outlines, minimal ornament. No bloom, gradients, scenery, text, grid lines or smoke. Fully transparent alpha background, opaque sprite cores, generous transparent padding. Each row a four-frame looping effect with constant scale and center anchor, original fantasy RPG effects easily readable at 32 screen pixels.

