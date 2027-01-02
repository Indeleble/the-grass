# Historia 023: La carga rehace el valle de la semilla y comprueba que es el mismo

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Arreglo de**: M2 de la revisión r396 (segunda parte). **Paga**: TD-440
> **Estado**: Bloqueada (022; archivos contados el 2027-01-02)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), regla 25; `partida/opciones-y-mods` (aprobada), regla 20 («valle no reconstruible»)
**ADR**: ADR-0012 (aprobado), D6, D11 y D13; ADR-0029 (aprobado), D2 y D15 · **Ensamblado**: Simulation y Content · **APIs de Godot**: ninguna
**Comprobado en el código (2027-01-02)**: `SessionLoad.Load` pide a quien llama una petición con el terreno ya generado. En producción nadie la construye: solo los tests, con un terreno de mentira. Tampoco compara la versión del generador ni el hash del valle.

## Criterios de aceptación
- [ ] CA-H023g-1: una función de `BaseGameContent` da, desde la cabecera, la petición de carga con el valle generado de su semilla; la usan SimCli y el juego.
- [ ] CA-H023g-2: si la versión del generador o el hash del valle no coinciden, la carga se rechaza con un estado propio («valle distinto»), no como «dañado», y sin montar la partida.
- [ ] CA-H023g-3: una partida creada sin río, guardada y cargada sigue sin río: tras un día da el hash de la partida no guardada.
- [ ] CA-H023g-4: si los sistemas ausentes no son los de la cabecera, la carga se rechaza y el detalle los nombra.
- [ ] CA-H023g-5: el solver de agua que da el programa es el que usa la partida cargada, también sin río.

## Archivos
Contados sobre el código (2027-01-02), 3 de producción:
- src/Simulation/Session/SessionLoad.cs
- src/Simulation/Saving/LoadResult.cs
- src/Content/BaseGameContent.cs

Tests: `Session/SessionLoadValleyTests.cs` (nuevo; con el valle generado, etiqueta `Slow` si pasa de 10 s) y `Session/SessionLoadTests.cs`.

## Notas de implementación
- `data/` no tiene tabla de ID renombrados: se pasa una `ContentAliasTable` vacía.

## Fuera de alcance
La instantánea del terreno (D6, vertical slice). Los subpasos guardados (TD-439).

## Dependencias
- Depende de: 022.
- Desbloquea: 015 y 028.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa los criterios de arriba y manda donde difiera.
- CA-1: con la petición común, una partida guardada carga `Loaded` con el mismo hash; que la usen SimCli y el juego se comprueba en la 015 y la 028.
- CA-2: un caso por versión y otro por hash; el detalle dice los guardados y los actuales (opciones-y-mods, regla 20).
- CA-4: uno de más y uno de menos; se rechaza antes de importar ninguna sección, con **motivo propio** (decisión del usuario, 2027-01-02), no «dañado».
- CA-5: con un solver de prueba; sin río no le llega caudal.
- CA-6 (nuevo): el valle se comprueba después de mods y datos (ADR-0012 D13): si difieren datos y valle, sin permiso sale `DataDiffers`; con permiso, «valle distinto».
- Tests: CA-2, CA-4, CA-5 y CA-6 en `SessionLoadModsTests.cs`. `SessionContinuityTests.SaveFile` escribe `GeneratorVersion = 1` y `ValleyHash = 0`; con CA-2 dejarían de cargar los tests que lo usan: se corrige ahí una vez.
- CA-4 cabe en `SessionLoad.cs` si la partida se monta dentro del último rechazo; si no, `WorldLoader.cs` es el cuarto archivo.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
