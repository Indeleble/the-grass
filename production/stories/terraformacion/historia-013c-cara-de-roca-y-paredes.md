# Historia 013c: Cara de roca y paredes

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-013c-cara-de-roca-y-paredes
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
**Condición previa**: permisos de la historia 001. Sale de partir la 013 (decisión del usuario, 2026-12-15).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 7
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-86a, CA-86b
**Requisitos**: TR-terra-005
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
- [x] La cara de roca a la vista es una entidad; cortarla la rebaja.
- [x] CA-86a: otro encargo que solo corta roca en las celdas de una pared es construible y la rebaja.
- [x] CA-86b: uno ajeno que rellena en ellas también lo es, y la pared sobre limo se trata como dice el criterio.

## Notas de implementación
- `RockFaces.cs` es el archivo que la 013 dejó sin hacer; la validación de paredes toca `WorkOrderValidation.cs` y `WallSupport.cs`.
- Si hace falta otro archivo de `src` o pasa de 6, parar y consultar.

## Fuera de alcance
- Piedra del corte y referencia de roca (013b).
- Herramienta de cantero (MVP no la exige).

## Archivos
- src/Simulation/World/Terraforming/RockFaces.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WallSupport.cs
- tests/Simulation.Tests/World/Terraforming/RockFaceTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: f9ad5bdc, no compila (falta RockFaces).
**Verde final**: 584 rápidas y 12 lentas de Terraforming en verde; build sin avisos; formato limpio. Revisión propia: sin bloqueos. Sin soak (desviación anotada); el hash de la partida no cambia (la cara de roca se deriva, no se guarda).

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `RockFaces.cs`, `WorkOrderValidation.cs`, `RockFaceTests.cs` · nueva pasada tras arreglar los dos defectos de la revisión retroactiva (filtro previo: premisas y batería rápida).

1. La roca entregada como estrato de la pila no se reconocía como pared — Consecuencia: con esa roca sobre limo se aceptaba cortar bajo su base — Propuesta: arreglado en 645e5493 (test d95a5f4c; fallo inicial: se esperaba `WallWithoutSupport` y se aceptaba).
2. Se rechazaba quitar entera una cara y cortar a su lado bajo su base — Consecuencia: encargo válido rechazado — Propuesta: arreglado en ad971d9a (test 7d62e1b1). Solo cuenta la roca que quita el área dibujada; la que alcanza un talud sigue siendo descalce (CA-86b).
3. La generación actual entrega los afloramientos sobre roca hasta el fondo, así que en mapas generados no salen paredes de roca, tampoco con el arreglo 1 (`Standing_RockInThePileOverRockAllTheWayDown_IsNoFace`) — Consecuencia: CA-86a no se da en un afloramiento generado — Propuesta: deuda (disparador: decidir si la base de un afloramiento sobre roca cuenta como base de pared).
4. La validación mira el estado final del encargo — Consecuencia: si se cancela tras el corte vecino y antes de quitar la roca, la cara queda descalzada (por lectura, sin test) — Propuesta: deuda (disparador: orden de servicio de los tramos o cierres con paredes de roca).

## Dependencias
- Depende de: production/stories/terraformacion/historia-013-roca-y-paredes.md (parte hecha); no a la vez con otra historia que edite `WorkOrderValidation.cs`
- Desbloquea: historia 016 de esta épica, con la 013b

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: defectos de la revision arreglados por r205 con su test antes; decisiones aceptadas en bloque por el usuario el 2026-12-16; pendientes menores anotados en las fichas
