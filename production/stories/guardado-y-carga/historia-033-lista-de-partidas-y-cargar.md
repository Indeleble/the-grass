# Historia 033: La lista de partidas y cargar una

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (025, 029 y 031; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 2 (texto de lista vacía), 23 y 25; `partida/opciones-y-mods` (aprobada), regla 20
**Pruebas**: `pruebas.md` de la misma carpeta: CA-02 (desde el menú de pausa), CA-25, CA-28, CA-30, CA-31 y CA-35
**ADR**: ADR-0012 (aprobado) D13 y D14, ADR-0027 (aprobado) · **Ensamblado**: Game y Presentation · **APIs de Godot**: escena de interfaz
**Paga**: TD-525 (textos del rechazo por datos o mods distintos, y la pregunta al jugador).

## Criterios de aceptación
- [ ] CA-H033g-1: «Cargar partida» abre la lista, de la más reciente a la más antigua, con los datos de la regla 23; vacía, dice «No hay partidas guardadas».
- [ ] CA-H033g-2: botón, doble clic o Intro cargan la partida elegida; se entra en pausa a 1x.
- [ ] CA-H033g-3: cada rechazo muestra su propia frase traducida y el detalle plegado (dañado, versión más nueva, versión anterior, falta contenido, valle distinto, archivo que ya no está) y al cerrar se vuelve a la lista con la partida en curso intacta. Un test recorre todos los motivos y ninguno queda sin texto.
- [ ] CA-H033g-4: con datos o mods distintos pregunta si entrar igualmente; «Cancelar» tiene el foco.
- [ ] CA-H033g-5: leer la lista no bloquea el hilo principal.
- [ ] CA-H033g-6: jugado entero: abrir una zanja y un camino, guardar, cerrar el juego, abrirlo, cargar y seguir; todo está donde estaba.

`[PREGUNTA: aplicada la recomendada: hasta la 034, cargar con cambios sin guardar los pierde sin avisar; la 033 y la 034 se entregan seguidas]`

## Archivos
Contados sobre el código (2027-01-02), 5 de producción:
- src/Game/Saves/SaveListPanel.tscn (nuevo)
- src/Game/Saves/SaveListPanel.cs (nuevo)
- src/Presentation/Saves/LoadMessages.cs (nuevo: motivo → texto)
- src/Game/Saves/GameSaves.cs
- src/Game/Valley/ValleyView.cs

Tests: `tests/Presentation.Tests/Saves/LoadMessagesTests.cs` (nuevo).

## Dependencias
- Depende de: 025, 029 y 031.
- Desbloquea: 034.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
