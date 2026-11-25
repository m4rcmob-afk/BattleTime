# Presentación, finales y créditos

## Recorridos

- **Derrota:** negro, fractura y dispersión del alma dorada; título GAME OVER con alfabeto de píxeles nativo, mensaje progresivo y botones Reiniciar / Salir. Las opciones se habilitan al terminar la presentación, a los 3,1 s. La música de batalla se desvanece.
- **Reiniciar:** transición negra; encuentro nuevo con 20 HP, tres objetos y los tres jefes con su salud inicial. La música de pelea vuelve al principio. Se entra en el punto posterior a la cinemática de 13 s.
- **Salir de la derrota:** vuelve a reproducir la apertura del título con su sonido, el fondo y la entrada de los botones del menú.
- **Victoria:** emblema dorado animado, título y mensaje. A los 4,5 s comienza a subir; a los 7,7 s da paso a los créditos y a Last Goodbye.
- **Créditos del menú:** usan la misma presentación animada y la música asignada previamente. Incluyen desplazamiento automático, pausa, avance y regreso al menú. El agradecimiento final queda visible y la música continúa.

El HUD conserva el área de colisión y los controles existentes. Se añaden marcos de esquina, placa de turno, tarjeta de vitalidad, barra roja con poca salud y botones con selección animada. El menú principal conserva su apertura sincronizada y añade una guía de navegación.

## Recursos y reproducción

Los PNG están en `Assets/Resources/Presentation`:

- `SoulDefeat_v1.png`: 32 fotogramas, 8 columnas por 4 filas; secuencia no cíclica.
- `VictoryCrest_v1.png`: 32 fotogramas, 8 columnas por 4 filas; bucle compartido por victoria y créditos.

Se generaron con la herramienta integrada image_gen. La hoja de derrota recibió una segunda pasada para eliminar el velo blanco del fondo. Se conservaron los originales generados fuera del proyecto y se copiaron las versiones seleccionadas al directorio de recursos. Las imágenes usan alfa, interpolación entre fotogramas y posiciones calculadas con tiempo sin escala. La tasa real de presentación depende del dispositivo; 32 fotogramas dibujados no equivalen a 60 dibujos nuevos por segundo.

`BattlePresentation` controla los tiempos y ambas entradas a créditos. `PresentationSheetPlayer` reproduce los atlas mediante `AtlasFrameBlender`; `PixelWordGraphic` construye los rótulos sin depender de fuentes instaladas. `MainMenuSequence` controla la navegación y las pistas. `BattleUI` comparte los estilos del HUD y los botones.

La referencia de derrota es la secuencia de negro, fractura del alma y presentación del final descrita en [Game Over](https://undertale.wiki/w/Game_Over). La implementación utiliza el alma dorada y textos de BattleTime.

## Validación del 24/11/2026

La prueba `BattleTime/Validate animated endings and credits` pasó en Unity 6000.6.0f1. Comprueba derrota, existencia de geometría del rótulo, reinicio completo sin repetir cinemática, reproducción de la apertura al salir, créditos desde el menú, victoria, cambio a Last Goodbye y posición final del agradecimiento. La última ejecución terminó con `BATTLETIME_ENDING_FLOW_PASS`, sin excepciones durante ese recorrido. La validación de combate también pasó con sus doce familias de ataques.

Se revisaron las capturas de `Docs/Previews/Endings`: `SoulFracture.png`, `Defeat.png`, `HUD.png`, `OpeningReplay.png`, `MenuCredits.png`, `Victory.png`, `VictoryCredits.png` y `CreditsThanks.png`. Se corrigieron durante la revisión el anclaje superior de las entradas de créditos y el CanvasRenderer del alfabeto de píxeles. Las capturas de derrota pueden mostrar el mensaje a mitad de escritura porque se toman al habilitarse los botones. Esta entrega se verificó en el editor; no incluye una compilación WebGL nueva.

## Prompts utilizados

### Derrota

Game UI VFX sprite sheet for BattleTime, a dark illustrated pixel RPG. ONE production texture, EXACT 8 columns x 4 rows =32 equal square cells, reading order left-right top-bottom. Transparent alpha background. Each cell contains one golden yellow/orange pixel heart soul centered at same anchor and scale, consistent exact silhouette. 32 sequential frames for a DEFEAT animation, not a loop: frames0-5 intact small glowing golden heart slowly losing light;6-11 a single central jagged black crack opens;12-17 the TWO halves separate gently;18-25 the same halves break into a small number of angular gold fragments expanding radially;26-31 only sparse fading tiny gold sparks, almost empty finalframe. Heart about50percent cellwidth at start, fragments remain within eachcell throughout. Crisp coherent pixel contour, flat yellow body orange shadow, restrained soft gold halo only. No red hearts, no wings, no weapons, no characters, no lettering, no background, no grid lines, no labels or frame numbers, no checkerboard drawn in. Consistent grid alignment and transparent padding in every equal cell. Sheet aspect ratio2:1.

### Limpieza de derrota

BACKGROUND EXTRACTION ONLY. Preserve this exact 8-column 4-row 32-frame golden heart fracture sprite sheet, exact positions, canvas size, heart shapes and all fragments. The current white background is unwanted. Remove ALL white/offwhite haze behind and between the hearts, including the corners, into genuine fully transparent alpha0. Keep heart bodies and fragments opaque. Preserve yellow/orange edges and only very small gold halos. Empty pixels must have alpha0, NOT translucent white. NO added background, NO repaint, NO new arrangement, NO grid, NO text. Deliver same 1774x887 transparent PNG cutout sheet with all32frames intact.

### Victoria y créditos

Production game VFX spritesheet for BattleTime victory and credits. EXACT 8 columns x4 rows, 32 equal square cells on a genuinely transparent alpha background, sheet2:1 landscape. Same centered emblem in every cell: a small golden yellow heart soul between TWO symmetric stylized feathered gold wings, three tiny gold triangular ornaments below. A restrained ceremonial winged-heart crest, crisp pixel-edged RPG art, bright cream highlights amber shadows. 32-frame SEAMLESS LOOP: gentle wing feather movement and four small star twinkles orbiting slowly around the emblem, very subtle halo breathing, same size anchor silhouette allframes. Frame31 should closely matchframe0 so the wrap is invisible. Each emblem including wings and twinkles fits inside its owncell with generouspadding. Consistent precise grid, no changing heart shape, no spinning, no breaking, no background, no scenery, no characters, no text no lettering no numbers no gridlines no checkerboard painted in. Designed to be readable small on pureblack UI, gold/amber/ivory palette only, no rainbow. Sheet is isolated cutout VFX, not an illustration poster.

### Limpieza de victoria

BACKGROUND EXTRACTION ONLY on supplied 8x4 golden winged-heart crest animation sheet. Keep the exact32 emblems, wings, hearts, three triangles and four small star twinkles, at exactly same positions and sizes, same 1774x887 canvas. Remove ALL cloudy beige shield-shaped glow, smoke, yellow haze, colored noise and background between and behind each emblem. All space outside solid gold wings/hearts/triangles and actual star twinkles must be fully transparent ALPHA0, including every cell edge and corner. Each emblem should float cleanly on pure black when composited with no rectangular gray patches or colored backdrop. Preserve opaque gold artwork and tiny glow just around star points, keep crisp outlines. No redraw no reposition no new elements no text no grid no checkerboard. Genuine transparent PNG cutout with exact8columns4rows.
