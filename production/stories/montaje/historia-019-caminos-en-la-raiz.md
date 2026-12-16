# Historia 019: Los caminos en la raíz — comandos, códecs, procesos y estado

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista (espera a sus dependencias, entre ellas la 020)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-019
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 6 y 8
**Requisitos**: TR-cam-008, TR-cam-011
**ADR**: ADR-0029 (aprobado), D1, D3 y D4 («entran con su épica»); ADR-0003, ADR-0012, ADR-0014 (aprobados)
**Resumen del ADR**: la raíz registra comandos, códecs, procesos y estados de cada sistema; falla al montar si falta un códec o un estado del hash no se puede guardar.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-12, corregido en la revisión r36)**: `src/Simulation/Roads/` no existe; `src/Simulation/Session/` sí (009), sin `GameSession` hasta 010a. Las historias de caminos (010, 011, 016, 018, 020, 021, 023) declaran comandos y procesos y dejan su registro a la raíz. `roads.build` pide encargos por el puerto de terraformación 014a, que monta la [020](historia-020-terraformacion-en-la-raiz.md); esta historia sustituye su neutro de `IRoadFootprintReader` por la red real.

## Criterios de aceptación
- [ ] CA-MON019-1: `GameSession.Build` registra con su manejador y su códec `roads.build`, `roads.cancel`, los comandos de editar (`roads.move_node`, `roads.split_section`, `roads.delete_segment`, `roads.dismantle`) y `roads.rescue`; quitar un códec hace fallar `Build` nombrando el comando.
- [ ] CA-MON019-2: los procesos de caminos (`roads.daily`, `roads.route_grid`, el agua de cada sitio y `roads.rescue`) están en la lista dorada con su fase y sus aristas; el rescate, al final de la fase 2. Los identificadores que aquí no se nombran (agua de cada sitio) son los que declare caminos 016; la lista dorada los fija por su ID, no por descripción. El corte de la pasarela (caminos 018) queda fuera hasta la épica pasarelas (recorte del 2026-12-16).
- [ ] CA-MON019-3: la red, el uso, el barro, los estados, el agua de cada sitio, `RouteGridStep` y `DailyChangeStep` entran en el hash y en el guardado (caminos 021); guardar, cargar y continuar da el mismo hash.
- [ ] CA-MON019-4: el agua de cada sitio lee la lámina del agua montada en 018, sin doble.
- [ ] CA-MON019-5: un `roads.build` en un mundo montado por la raíz crea el tramo y su encargo de terraformación, sin dobles de terraformación.
- [ ] CA-MON019-6: lo que aún no tiene sistema (plantas retiradas, posiciones de colonos) tiene neutro `Absent…` anotado en `AbsentSystems`.

- [ ] ~~CA-MON019-7~~ **Aplazado a la épica pasarelas (2026-12-16; no cuenta para cerrar esta historia)** (hidrología CA-19g): GIVEN una pasarela sobre un cauce y una crecida que pasa de su tablero y baja THEN el hash del agua es igual que sin la pasarela, hidrología no publica ningún estado del tablero y la cota publicada bajo él es la del agua; el Cortado lo pone caminos.

## Notas de implementación
- Los parámetros de caminos salen de `BaseGameContent.Load` (004); las tablas `road_*` ya están en la lista de SimCli.
- `IPassability` queda disponible en la raíz para las rutas cuando entren con su épica.
- Revisión r36: cambia el hash de SimCli a propósito; el soak se resuelve como dice 017 (lista de ausentes esperada + renovar la línea base con OK).
- Revisión r36: `SessionTerraforming.cs` es de 020; aquí solo se sustituye el neutro de `IRoadFootprintReader`. Si eso pide más que pasar la red real al puerto, se para y se consulta.

## Fuera de alcance
- Montar terraformación. Rutas. Vista de caminos.

## Archivos
- src/Simulation/Session/SessionRoads.cs (nuevo)
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionTerraforming.cs
- tests/Simulation.Tests/Session/SessionRoadsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 010a; caminos 010 (sin la 010d), 011, 014, 015, 016, 020, 021 y 023. **Recorte del 2026-12-16 (decisión del usuario, scope-check de caminos):** la pasarela (caminos 018, 029a, 029b, 029d, 029e, 029f, 029g y 010d) pasa a la épica aplazada [pasarelas](../../epics/pasarelas.md); esta historia ya no depende de ella ni registra sus reglas, y registra la fuente de la rejilla de rutas sin tableros. Cuando se haga la pasarela, su épica registrará lo suyo en la raíz; [020](historia-020-terraformacion-en-la-raiz.md) (terraformación en la raíz).
- Desbloquea: caminos 022 (determinismo de la red).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
