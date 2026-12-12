# Historia 002: Trabajo de un tramo y material de muro (F3, F5)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r63-terraformacion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), F3 y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-10b, CA-15, CA-25; trabajo de la roca: CA-67, CA-80, CA-81, CA-82, CA-83, CA-83b, CA-84, CA-84b, CA-85
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado)
**Resumen del ADR**: aritmética exacta en enteros; horas en milésimas.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: volúmenes con el tipo `Volume`; sin coma flotante en estado.
- Prohibido: constantes de balance en el código.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-25: el tramo de ejemplo cuesta 116 h; todo a 0, 0 h.
- [ ] CA-10b: 10 m³ de roca de afloramiento con factor 6, 2 y 20: 120, 40 y 400 h.
- [ ] CA-15: 30 m de muro de piedra de 1,5 m: 22,5 m³ y 180 h.
- [ ] Los ejemplos de profundidad de F3 (49,2 h, 88,8 h y 25,2 h) salen exactos, y el resultado no cambia al trocear una parte.
- [ ] CA-67 y CA-85: roca que no es de afloramiento con `factor_trabajo_roca_macizo` e incremento por metro; la capa superior de una meseta cuesta como macizo y el afloramiento por encima de su base con `factor_trabajo_roca`.
- [ ] CA-80, CA-81, CA-82 y CA-84b: en un afloramiento, por encima de la base con `factor_trabajo_roca` y por debajo con macizo y p desde la base (25,2 h; 37,2 h en uno o dos bloques).
- [ ] CA-83 y CA-83b: en roca que no es de afloramiento, p se mide desde la superficie inicial, aunque otro encargo ya la haya rebajado.
- [ ] CA-84: si el afloramiento ya desapareció, cortar bajo su base cuesta lo mismo (la base sigue en la referencia).

## Notas de implementación
- La roca se parte en la cota de referencia y p se mide en el centro de cada parte (F3).
- La referencia de profundidad ya existe: `TerrainGrid` la lee de `InitialTerrain.ReferenceSurface` (derivada de la generación, no se guarda). La base del afloramiento entra como argumento; de dónde sale la da la 013a.

## Fuera de alcance
- Taludes (003); transporte.

## Archivos
- src/Simulation/World/Terraforming/SegmentWork.cs
- src/Simulation/World/Terraforming/WallMaterial.cs
- src/Simulation/World/Terraforming/RockWork.cs
- tests/Simulation.Tests/World/Terraforming/SegmentWorkTests.cs
- tests/Simulation.Tests/World/Terraforming/RockWorkTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~RockWorkTests|FullyQualifiedName~SegmentWorkTests"`: con solo las firmas, fallan los de `RockWorkTests` y `SegmentWorkTests` con `System.NotImplementedException : The method or operation is not implemented.`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-001-parametros-en-datos.md y production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md
- Desbloquea: historia 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
