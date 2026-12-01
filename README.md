# BattleTime

Videojuego 2D de combate por turnos y evasión desarrollado con Unity por Los brawhallas.

## Jugar en el navegador

[Abrir BattleTime](https://m4rcmob-afk.github.io/BattleTime/). Pulsa **Cargar BattleTime** y después haz clic dentro del juego para activar el audio. Puedes usar pantalla completa o abrir el reproductor aparte.

La carpeta `Web` contiene la portada y la compilación WebGL. GitHub Actions publica esta carpeta en Pages al subir cambios a `main`. La primera descarga del juego es mayor que las siguientes; se recomienda jugar con teclado en un navegador con WebGL 2.

Para actualizar la versión web, exportar desde Unity 6000.6.0f1 con el método de editor `WebReleaseBuilder.Build` (destino `Web/game`) y ejecutar `python Tools/prepare_web_release.py` antes de guardar los nuevos archivos en Git. El cargador utiliza descompresión de Unity para funcionar en alojamiento estático.

`Web/game/build-info.json` identifica la compilación publicada con su commit de origen, fecha UTC y hashes de los archivos. El portal utiliza esa identificación para cargar la nueva versión sin reutilizar archivos antiguos de la caché.

Si los datos del juego superan el límite de GitHub, el preparador los divide en partes de 48 MiB. El cargador comprueba su integridad y las reúne automáticamente antes de iniciar Unity.

## Abrir el proyecto

1. Instalar Git LFS y ejecutar `git lfs install` antes de clonar.
2. Clonar este repositorio. Si ya está clonado, ejecutar `git lfs pull` para descargar el video de la cinemática.
3. Añadir la carpeta del proyecto a Unity Hub y abrirla con Unity **6000.6.0f1**.
4. Abrir `Assets/Scenes/MainMenu.unity` y pulsar Play.

Unity regenerará `Library`, `Temp`, `Logs` y los archivos del IDE. Estas carpetas no se versionan. El proyecto conserva sus recursos en `Assets`, los paquetes en `Packages` y su configuración en `ProjectSettings`.

## Controles

- Flechas o WASD: mover el alma.
- Shift: movimiento de precisión.
- Z, Enter o espacio: confirmar o atacar.
- C: utilizar un objeto durante el turno del jugador.

## Documentación

`Docs` contiene las especificaciones, las capturas, las entregas del proyecto y la exportación de la cinemática. Los archivos AVI se almacenan mediante Git LFS.

## Equipo y referencias

Marco Arturo Cabrera Escobar, Jheremy Jhostin Ramirez Arcani y Alan Steven Torrez Lopez.

Proyecto académico de aficionados con referencias a UNDERTALE y DELTARUNE. Las obras y los recursos de terceros pertenecen a sus respectivos autores; los créditos del juego detallan las referencias y las pistas utilizadas.
