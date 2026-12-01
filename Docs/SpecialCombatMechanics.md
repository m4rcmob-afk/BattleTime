# Fases especiales de combate

Se restauraron los sprites originales de dagas, ondas y virotes. Los tres atlas AdvancedProjectiles se retiraron. Las seis variaciones adicionales usan los proyectiles originales.

Cada ronda coordina las salvas normales de los tres jefes durante sus primeros 14 segundos. La fase especial comienza cuando las trayectorias y disparos pendientes han terminado, sin borrarlos. Tiene preparación, emisión y recuperación y conserva las últimas trayectorias antes de devolver el turno. La rotación alterna entre los jefes disponibles; los derrotados no disparan.

- Guardia: alma fija en el centro y escudo direccional. Los tres jefes alternan lanzas: Jheremy normales, Steven rápidas rojas y Marco doradas que giran antes de llegar. Una marca dorada anticipa el lado final del giro. Cada llegada deja un margen antes de la siguiente.
- Marco: columnas de fuego anunciadas con 0,85 segundos de antelación. Dos columnas adyacentes quedan libres y el corredor cambia con cada ciclo.
- Steven: cañones exteriores desde ángulos oblicuos que fijan la posición del jugador. Línea de aviso durante 1,1 segundos, expansión del rayo, disparo sostenido, contracción y retirada. La colisión sigue el mismo segmento y ancho que se dibuja. Jheremy apoya durante la recuperación; Steven apoya con virotes en la recuperación de los pilares.
- Cámara: desplazamiento y zoom leves exclusivamente del escenario; la arena y los controles no se rotan.

Atlas nuevo: `Assets/Resources/Combat/SpecialMechanics_v1.png`, cuadrícula 4×4. Filas: fuego, cañón, lanza, escudo. Importación con filtro Point para conservar los bordes definidos.

Marco usa `Assets/Resources/Combat/Marco_Command_v1.png`: 16 poses nuevas en 4×4, alzando su única arma y extendiendo la mano. La preparación avanza a 12 poses por segundo, sostiene el gesto y vuelve gradualmente a reposo al terminar.

## Formaciones y coordinación ampliadas

El cierre ya no espera una duración fija: cuando terminan las emisiones previstas, las marcas, los impactos y los proyectiles pendientes, se devuelve el turno tras una transición de 0,25 segundos (hasta 0,55 para terminar el gesto de Marco). Los proyectiles que ya abandonaron el área visible y siguen alejándose no prolongan el cierre por su temporizador; las trayectorias que pueden regresar se conservan.

- Jheremy tiene seis salvas normales frente a cuatro por cada otro jefe, con dos enlaces adicionales entre combinaciones. También apoya con dagas durante los pilares y después de los cañones.
- La guardia contiene veinte lanzas con llegadas escalonadas cada 0,68 segundos. Jheremy ocupa aproximadamente la mitad de las emisiones y combina trayectoria directa con fintas de pausa/aceleración. Marco alterna giros de 90°, reversos de 180° y doble giro, con señal del lado final. Steven alterna lanzas rápidas. Los jefes derrotados se excluyen.
- Los pilares alternan corredores adyacentes, laterales y opuestos. Jheremy lanza dagas durante la preparación y Steven virotes en la recuperación.
- Cuatro formaciones de cañones: doble corredor (2), cerco (4), secuencia giratoria (4) y triple cruce (3). Cada uno mantiene su propio origen, objetivo fijado, carga, disparo y retirada. Las secuencias usan retardos de 0,18 o 0,28 segundos; cada ciclo dura 3,6 segundos para no cortar el último disparo.
- Se reutilizan los sprites originales y el atlas especial ya existente; no se sustituyen modelos.

## Variantes de dirección

Las salvas alternan por ronda y número de emisión entre sus dos ejes. Se mantienen los sprites originales: cambian el origen, la trayectoria, los avisos y las colisiones. La rotación se calcula en las coordenadas normalizadas de la arena de 780 × 350, conservando el tiempo de cruce y la proporción de los corredores seguros.

- Trece familias tienen variantes de eje: lluvia, pinza, retorno, carriles de ondas, barridos, barreras de color, túnel, dagas entrelazadas, lluvia de filos, corredor estelar, fuego cruzado, tenaza real y cerco del trono.
- Los pilares de Marco alternan columnas que nacen del suelo y filas que crecen desde el lateral. Cada ciclo conserva sus huecos y los 0,85 segundos de aviso. Las paredes del cerco avanzan desde izquierda/derecha o desde abajo/arriba.
- Los disparos dirigidos pueden originarse también arriba o abajo; calculan su puntería después de elegir el origen. Las dagas de apoyo, las cuchillas de la tormenta y las grietas de Steven alternan orientación. Los cañones conservan sus formaciones oblicuas y radiales.
- Las ondas y los retornos oscilan transversalmente a su trayectoria, también cuando se desplazan en vertical. La colisión de las grietas sigue su orientación visual.

La validación del editor comprueba ambas orientaciones de las trece familias, los límites de aparición y la rotación del eje de movimiento, además de los turnos completos y las fases de supervivientes.

## Generación de los atlas existentes

Herramienta integrada image_gen. Prompt de refinamiento: redraw exact 4×4 gameplay effects sheet in restrained low-resolution pixel art; four frames per row (fire pillar, mechanical cannon, cyan spear, golden shield); eight flat colors per effect, dark outline, no gradients, bloom, smoke, scattered particles or filigree; transparent background and clear silhouettes.

Prompt de Marco: identity-preserving 16-frame 4×4 pixel-art command animation; preserve face, glasses, purple-gold cape and ONE red/cyan polearm; brace, raise weapon, extend free hand commanding the shield, settle into sustained pose; constant full-body scale and ground baseline, transparent background, no duplicated weapons or body warping.
