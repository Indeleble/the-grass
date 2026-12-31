# Historia 043: Quitar una compuerta sin tocar la acequia

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (007 y la decisión sobre puntas y esquinas)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1245: creada)

## Contexto
**Origen**: decisión del usuario, 2026-12-31: una compuerta se puede quitar sola y el borde queda cerrado. No cabe en la 006 ni en la 037 (pasarían de 5 archivos).
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6 («Quitar una compuerta»), Estados y caso 8.
**Pruebas**: CA-73.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (D1, D6 y nota del 2026-12-31), ADR-0003, ADR-0008; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- No hay compuertas: las traen la 002 (registro), la 003 (agua del borde) y la 007 (partida). La 002 solo quita todas las de una acequia, no una.
- Sin compuerta, la fila de una cara con canal lleva la apertura a 1000.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] `gates.remove`, con el id de la compuerta, la quita del registro al instante, sin obra (D129). La acequia, sus soleras y las demás compuertas no cambian.
- [ ] De borde y abierta, en un tramo recto: desde el paso siguiente no sale agua por ese lado.
- [ ] A través y cerrada: la cara vuelve a 1000 y el agua pasa desde el paso siguiente.
- [ ] El balance es exacto en los dos casos.
- [ ] Se puede volver a poner una compuerta en la misma cara, y nace como cualquiera nueva.
- [ ] Un id que no existe, o ya quitado, se rechaza con su motivo y sin cambiar nada; dos órdenes iguales en el mismo paso: la segunda se rechaza.
- [ ] La orden se codifica y descodifica igual. Quitar, guardar y cargar da el mismo hash que no parar.
- [ ] La pueden dar el jugador, un sistema o un mod.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/HydraulicWorks/RemoveGateCommand.cs` (nuevo: orden, registro, códec y motivos, como la 053 de obras)
- `src/Simulation/HydraulicWorks/RemoveGateHandler.cs` (nuevo)
- `src/Simulation/HydraulicWorks/Gates.cs` (lo crea la 002)
- `src/Simulation/Session/SessionDitches.cs`
- `src/Simulation/Session/SessionCommands.cs`
Tests: `tests/Simulation.Tests/HydraulicWorks/RemoveGateTests.cs` y `tests/Simulation.Tests/Session/SessionGatesTests.cs`.

## Fuera de alcance
- El botón «Quitar»: [017](historia-017-la-ficha-de-la-compuerta.md). Quitar la acequia entera: [037](historia-037-las-compuertas-se-van-con-su-acequia.md). En un conducto: [027](historia-027-cruces-de-compuertas-muros-y-acequias.md).

## Preguntas abiertas
- **Decide el usuario:** al quitar una compuerta de borde puesta en una punta o en una esquina, ¿el lado queda tapado? La decisión dice «el borde queda cerrado», pero en esos lados el agua sale sola si el terreno de fuera está más bajo (regla 3). Recomendada: que vuelva a valer la regla 3, como si nunca hubiera habido compuerta. Sin respuesta, la historia no pasa a `Lista`.
- `[PREGUNTA: aplicada la recomendada: orden gates.remove]`.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba.

## Qué cambia en el hash, la huella y el soak
Sin usar la orden, nada.

## Dependencias
- **Depende de**: 007 y la respuesta sobre las puntas y las esquinas.
- **Desbloquea**: 017 y 027.
- **En serie con**: 012 y 037 (`SessionDitches.cs`).

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
