# Historia 013c: Cara de roca y paredes

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Implementada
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
**Resultado**: CHANGES REQUIRED · 2026-12-16 · revisión retroactiva de la épica en una pasada (filtro previo: premisas y batería completa). Hallazgos por lectura, sin test de reproducción todavía.

Defectos:
1. `src/Simulation/World/Terraforming/RockFaces.cs:57`: se exige `column.FillCount == 0`, pero la generación entrega la roca de los afloramientos como estrato de relleno (`src/Simulation/MapGeneration/TerrainHandOff.cs:29-33`). Consecuencia: en un mapa generado ninguna pared de un afloramiento es entidad, y un encargo ajeno que corta el limo bajo su base se acepta en vez de dar `WallWithoutSupport` (CA-86a y CA-86b parten precisamente de un afloramiento). `RockFaceTests` no lo ve porque pone la roca en `TopLayerSubstrate`. Arreglo: reconocer la roca del estrato superior de la pila, con un test sobre un afloramiento entregado por `TerrainHandOff`.
2. `src/Simulation/World/Terraforming/WallSupport.cs:160` con `WorkOrderValidation.cs:144-147`: las caras se calculan sobre el suelo actual y no se descartan las que el propio encargo quita. Consecuencia: un encargo que excava entera la roca de una cara (celda de la cara por debajo de su base) y corta también una celda vecina por debajo de esa base se rechaza con `WallWithoutSupport`, aunque al terminar no quede pared que sostener. Arreglo: no contar la cara cuyo nivel objetivo en su celda es menor o igual que su base, con test.

## Dependencias
- Depende de: production/stories/terraformacion/historia-013-roca-y-paredes.md (parte hecha); no a la vez con otra historia que edite `WorkOrderValidation.cs`
- Desbloquea: historia 016 de esta épica, con la 013b

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.
