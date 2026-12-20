# Historia 053: Las guías en el valle: líneas cortas, icono, candado y teclas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 049 y 045). **No prioritaria**, como la 049.
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: propuesta P-3 del análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md` (primera de dos fichas) y hallazgo H1 de `auditoria-spikes-2026-12-19.md` (puntos 5 y 6). La 049 deja las guías en la lógica (`AlignmentGuides`); aquí se ven y se manejan con el teclado.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Guías de alineación» (A1: el tramo de referencia se resalta y el 0° se ve; A3: líneas de `longitud_visible_guia_m` con desvanecimiento, una forma, un color y un trazo por guía, icono con su valor junto al punto y candado si está bloqueada; la suprimida solo tenue; la línea «torcida» si un nodo saca el punto de la guía); regla 2c (Mayús mantenida con alternativa de alternar); `interfaz/camara-y-controles` (aprobada), regla 19, fila Trazar (4): «Z: guía paralela (alterna) · Y: guía perpendicular (alterna) · K: bloquear o soltar · Mayús (mantener): ángulo por pasos · Esc o clic derecho: volver (primero suelta la guía y el bloqueo)».
**Prototipo**: `prototypes/alineacion-trazado/INFORME.md`, hallazgos 5 y 7 y cambios propuestos 4, 5 y 6.
**ADR**: ADR-0011 (aprobado): acciones con nombre en `data/`; ADR-0017 (aprobado) D9 (marcas en el mundo: sin sombreado, sin niebla, nunca solo por color); ADR-0027 (aprobado): textos en `data/locale`.
**Ensamblado**: Game · **APIs de Godot**: `MeshInstance3D`/`ImmediateMesh`, `Label3D`

## Criterios de aceptación
- [ ] CA-H053-1: `controls.jsonc` añade en el contexto de Trazar las acciones de guía paralela (Z, alterna), perpendicular (Y, alterna), bloquear o soltar (K) y ángulo por pasos (Mayús mantenida, con su alternativa de alternar, regla 2c; Mayús+rueda sigue siendo el límite de pendiente, regla 19); Y y Z se asignan por letra `[PREGUNTA: aplicada la recomendada: por letra, como las demás de Trazar; en QWERTZ quedan lejos, pendiente de preguntar al usuario, auditoría de spikes 3.4]`; la validación de arranque de distribuciones (QWERTY, AZERTY, QWERTZ, `camara-y-controles` regla 20, línea 199) sigue en verde. `RoadToolNode` las lleva a `AlignmentGuides` (049) y Esc o clic derecho sueltan primero la guía y el bloqueo (CA-H049-6).
- [ ] CA-H053-2: la guía activa se dibuja como una línea de `guide_visible_length_m` desde su punto de referencia, con desvanecimiento, y con su forma, color y trazo propios; junto al punto, su icono con el valor (texto de `tools.guide.*` de la 049) y un candado si está bloqueada; la suprimida, tenue; el tramo de referencia del ángulo, resaltado, con el 0° visible; una guía «torcida» se dibuja distinta (regla 11).
- [ ] CA-H053-3: las líneas se rehacen solo cuando cambia la guía o su punto, sin reservar memoria por fotograma.
- [ ] CA-H053-4 (captura, la revisa el usuario): paralela a 4 m de un camino, bloqueada; perpendicular automática desde un tramo; ángulo por pasos con Mayús; una guía torcida por un nodo cercano; semilla anotada.
- [ ] CA-H053-5 (decisión del usuario, 2026-12-20): las guías Z y Y tienen además un botón en la interfaz del jugador, con el mismo efecto que la tecla, que muestra si la guía está activa y que se maneja con el ratón sin teclado. Texto del botón en `data/locale/`. [PREGUNTA: aplicada la recomendada — la 053 ya toca `controls.jsonc` y la entrada de la herramienta; el botón suma al menos un archivo de interfaz. Antes de pasarla a `Lista`, `/story-readiness` recuenta los archivos y, si pasan de 5, se parte en 053b «botones de las guías».]

**Qué debe mirar el usuario en la captura**: que cada guía se distingue sin color (forma, trazo e icono), que las líneas no cruzan el mapa, que el candado y el valor se leen junto al punto y que se ve contra qué tramo se mide el ángulo.

## Archivos
Producción: 3, recontados contra `0f66c30e`.
- src/Game/Tools/GuideLines.cs (nuevo: líneas, iconos, candado y referencia)
- src/Game/Tools/RoadToolNode.cs (acciones de guía y orden de «volver»)
- data/game/controls/controls.jsonc (Z, Y, K y Mayús en Trazar)

## Fuera de alcance
El campo de texto de J (054); guías en Pasarela, mover nodo y Acequia («propuesta sin probar», regla 11); la intersección de dos guías (descartada: «una sola guía gana», regla 11).

## Dependencias
- Depende de: 049 y 045 (crea el contexto de Trazar en `controls.jsonc` y pasa los parámetros de la 042 a la herramienta). En serie por `RoadToolNode.cs` con 040, 045, 046 y 048, y por `controls.jsonc` con 045 y 048.
- Desbloquea: 054.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura; la lógica es de la 049.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
