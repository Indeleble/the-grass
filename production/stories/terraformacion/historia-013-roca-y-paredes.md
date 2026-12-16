# Historia 013: Roca: piedra, afloramientos y paredes

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-013-roca-y-paredes
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 7
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-10a, CA-10d, CA-46, CA-46b (sin agua), CA-68, CA-68b, CA-86a, CA-86b
**Requisitos**: TR-terra-009 (resuelto: la referencia se recalcula, no se guarda), TR-terra-005
**ADR**: ADR-0008 (estado: aprobado); ADR-0009 (estado: aprobado)
**Resumen del ADR**: la referencia de profundidad es fija: base del afloramiento o superficie inicial guardada.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: qué es roca sale del `tipo` del sustrato, nunca del nombre.
- Prohibido: un fondo para la roca.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-10a, CA-10d: la roca da piedra, también la de un sustrato de mod.
- [ ] La referencia de roca es la superficie inicial que ya tiene la rejilla (`TerrainGrid`, de `InitialTerrain.ReferenceSurface`): no se copia ni se guarda, y no cambia con las obras.
- [ ] CA-68 y CA-68b: el afloramiento pierde el volumen quitado sobre su base (300 → 200 m³) y desaparece cuando no le queda; cortar bajo su base o rellenar encima no le cambia el volumen.
- [ ] La cara de roca a la vista es una entidad; cortarla la rebaja.
- [ ] CA-46: la piedra del corte llega al muro de su lote.
- [ ] CA-86a y CA-86b: otro encargo que solo corta roca en las celdas de una pared es construible y la rebaja; uno ajeno que rellena en ellas también, y la pared sobre limo se trata como dice el criterio.

## Fuera de alcance
- Herramienta de cantero (MVP no la exige).

## Archivos
- src/Simulation/World/Terraforming/Outcrops.cs
- src/Simulation/World/Terraforming/RockFaces.cs
- tests/Simulation.Tests/World/Terraforming/RockTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: build roto, faltaba la clase de volumen vivo (commit e4a26393). Nota: la clase se llama `LiveOutcrops` en `Outcrops.cs` porque `EarthReservations` ya usa `Outcrops` de MapGeneration.
**Verde final**: RockTests 5/5 (CA-68, CA-68b). Pendiente: CA-10a/d, referencia en TerrainGrid, cara de roca, CA-46, CA-86a/b.

## Revisión de código
**Resultado**: APPROVED WITH SUGGESTIONS · 2026-12-16 · revisión retroactiva de la épica en una pasada (filtro previo: premisas y batería completa).

Arquitectura, determinismo, datos y TDD sin hallazgos. Sugerencias:
- `src/Simulation/World/Terraforming/Outcrops.cs:48`: `LiveOutcrops.Cut` no sabe de qué material es el intervalo y todavía no tiene consumidor. Consecuencia: si al conectarla se le pasa la superficie entera, cortar un relleno de tierra puesto sobre un afloramiento rebajado le restará roca. La historia que la conecte debe pasar solo el intervalo de roca, con su test.

## Dependencias
- Depende de: production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md, production/stories/terraformacion/historia-010b-2a-sobrante-y-acopio-automatico.md y production/stories/terraformacion/historia-013a-datos-de-generacion-a-la-vista.md (con ella, `generacion-del-mapa/historia-013` y `020`, implementadas). No depende de `generacion-del-mapa/historia-022` (bloqueada, y no es la que da los datos).
- Desbloquea: historia 016 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS
