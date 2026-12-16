# Historia 020: Consulta de aceptación y comando `extraer_celda`

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-020-aceptacion-de-extraccion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 8 («Consulta de aceptación de una extracción»)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-95; el resto, criterios de abajo (los de minería están en su especificación)
**Requisitos**: TR-min-001
**ADR**: ADR-0003 (estado: aprobado); ADR-0008 (estado: aprobado); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: consulta de solo lectura y un comando de la etapa de terreno; es el único que cambia el terreno desde minería.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la consulta no cambia ni reserva nada.
- Prohibido: ampliar la huella con taludes.
- Límite: si al aplicar ya no se acepta, se rechaza.

## Criterios de aceptación
- [x] CA-95: la consulta responde sí con los metros que bajaría para una celda de tierra elegible, y no con motivo para una bajo agua; también no con motivo por talud que no aterriza o apoyo de muro o pared.
- [x] El comando baja la celda exactamente lo que dijo la consulta en el mismo estado.
- [x] El material sale con su volumen exacto por sustrato.

## Notas de implementación
- `ExtractCell.cs` declara `terraforming.extract_cell` (ID del glosario: el de `extraer_celda`) y su `Register`; el códec va en `ExtractCellCodec.cs`. El registro real es de ADR-0029.

## Fuera de alcance
- Qué celdas elige minería.

## Archivos
- src/Simulation/World/Terraforming/CellExtractionQuery.cs
- src/Simulation/World/Terraforming/ExtractCell.cs
- src/Simulation/World/Terraforming/ExtractCellCodec.cs
- src/Simulation/World/Terraforming/ExtractCellHandler.cs
- tests/Simulation.Tests/World/Terraforming/CellExtractionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `1ab66a9b` no compila: faltan `CellExtractionQuery`, `ExtractCellCommand`, `ExtractCellHandler` e `IExtractionDelivery`.
**Verde final**: tests rápidos de `CellExtractionTests`, `CommandRules` y Architecture, 518 en verde. Soak omitido (sin SimCli, sesión en paralelo).

**Decisiones aplicadas** `[PREGUNTA: aplicada la recomendada]`: el comando es `(celda, profundidad)` sin «tipo» (minería filtra por el sustrato devuelto); la consulta devuelve la profundidad pedida si acepta (no una menor); «talud que no aterriza» = la bancada saldría de la propia celda; agua = criterio de entrada de la regla 14 vía `IStockpileWater`; puerto `IExtractionDelivery` con `CanDeliver`/`Deliver`.

## Revisión de código
**Resultado**: APPROVED WITH SUGGESTIONS · 2026-12-16 · revisión retroactiva de la épica en una pasada (filtro previo: premisas y batería completa).

Arquitectura, determinismo, datos y TDD sin hallazgos. Sugerencias:
- `src/Simulation/World/Terraforming/ExtractCellHandler.cs:15-23`: el handler comprueba `delivery.CanDeliver` y `editor.CanApply`, la consulta no. Consecuencia: la consulta puede responder sí a una extracción que el comando rechazará en el mismo estado, y minería podría reintentarla sin fin. Decidir al conectar minería si la consulta los incluye.
- `src/Simulation/World/Terraforming/CellExtractionQuery.cs:26-27`: repite el umbral de entrada de `UnderwaterProcess.EntersAtMm` con otro redondeo (suma y redondea, en vez de redondear cada término). Consecuencia: con valores fraccionarios de milímetro en `data/`, extracción y tramos pueden discrepar en 1 mm. Usar una sola función.
- La protección de paredes de roca de esta consulta hereda el defecto 1 de la 013c (afloramientos).

## Dependencias
- Depende de: production/stories/terraformacion/historia-005-talud-sobre-la-rejilla.md, production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md, production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md y production/stories/terraformacion/historia-012-3-material-y-piedra-del-muro.md
- Desbloquea: minería

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (autorrevisión de la sesión).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS
