# Combate: repertorio y dificultad v2

Se amplía el primer combate a doce familias de ataques. Cada defensa dura 24 segundos; después se conserva el turno de atacar o usar objetos. Jheremy permanece a la izquierda, Marco al centro y Steven a la derecha.

| Jefe | Repertorio |
| --- | --- |
| Jheremy | Lluvia con hueco móvil, molinete desde las esquinas, pinza desde los laterales y dagas que regresan. |
| Marco | Ondas por carriles, órbita con sector abierto, barridos verticales y barreras azules/naranjas. |
| Steven | Abanicos dirigidos, espirales, virotes que se fragmentan y túneles con pasillo libre. |

Las rondas alternan dos variantes por jefe y terminan con una combinación de los tres. El repertorio completo aparece a lo largo de cuatro rondas. Si un jefe cae, sus eventos se reasignan a un superviviente con ataques de su propia familia.

La velocidad aumenta un 7 % por ronda hasta un 28 %. El daño es 2 durante las dos primeras rondas y 3 después. La invulnerabilidad tras recibir daño dura 0,65 segundos. Se conservan 20 HP y tres curaciones. Los avisos preceden a los ataques entre 0,48 y 0,70 segundos. Los disparos apuntados fijan su dirección durante el aviso; no persiguen al jugador.

Las **barreras azules** permiten quedarse quieto y las **naranjas** requieren movimiento mientras atraviesan el alma. El HUD indica la regla. Esta regla se aplica a las barras; el color de una daga o un virote normal no cambia su colisión. Flechas/WASD mueven el alma y Shift reduce la velocidad para maniobrar con precisión.

## Animación

El combate utiliza poses seleccionadas de las hojas existentes, con anticipación, golpe y recuperación. El desplazamiento y el retroceso se calculan con tiempo continuo. Se elimina del combate la deformación por flujo óptico que alteraba caras y armas entre poses. La cinemática conserva su sistema independiente. No se afirma que estas poses sean nuevos dibujos manuales ni que cada segundo contenga 60 dibujos distintos.

## Validación

La validación de Unity recorre cuatro rondas completas, confirma las doce familias y registra un máximo de 34 proyectiles activos dentro del presupuesto de 128. También verifica las reglas de las barreras, colisiones del núcleo sin brillo, invulnerabilidad ante golpes simultáneos, limpieza de proyectiles al pasar de turno, curación, selección de objetivo, golpe por temporización, repetición, derrota, victoria y reinicio. El test de repertorio usa invulnerabilidad para recorrer todos los eventos: comprueba funcionamiento, no representa una victoria humana ni garantiza el balance final.

Comandos del editor: `BattleTime/Validate first enemy and player turn` y `BattleTime/Preview first playable turn`. Capturas de ejecución: `Docs/Previews/Combat`.

## Referencias de diseño

Se toman como referencia la lectura de direcciones, los espacios seguros, los abanicos y los cambios de ritmo; se implementan combinaciones propias para estos tres jefes.

- [Tipos de ataque y reglas por color](https://undertale.wiki/w/Attack_type).
- [Undyne: direcciones de ataque](https://undertale.wiki/w/Undyne/In_battle).
- [Sans: presión y cruces](https://undertale.wiki/w/Sans/In_battle).
- [Lancer: proyectiles cruzados](https://deltarune.wiki/w/Lancer).
- [Jevil: órbitas y patrones rotativos](https://deltarune.wiki/w/Jevil).
- [Roaring Knight: túneles y cambios de ángulo](https://deltarune.wiki/w/Roaring_Knight).
