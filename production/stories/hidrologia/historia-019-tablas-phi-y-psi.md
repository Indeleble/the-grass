# Historia 019: Tablas φ y ψ del cubo exponencial

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-019-tablas-phi-psi
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: criterios de validación de ADR-0013
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D5; ADR-0004 (aprobado)
**Resumen del ADR**: dos tablas enteras Q16, φ(x) = (1 − e^−x)/x y ψ(x) = (x − 1 + e^−x)/x², paso 2⁻⁸ en [0, 16), interpolación lineal, generadas con `DetMath.Exp`.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: vector dorado; consulta entera.
- Prohibido: `Math.Exp`, `float`.
- Límite: error ≤ 2⁻¹⁵.

## Criterios de aceptación
- [ ] Error máximo ≤ 2⁻¹⁵ en una malla fina de [0, 16); para x ≥ 16, φ ≈ ψ ≈ 1/x.
- [ ] x = 0 da φ = 1 y ψ = 1/2 en Q16; un x negativo lanza `ArgumentOutOfRangeException`.
- [ ] Vector dorado del contenido de las dos tablas.

## Notas de implementación
- Cambiar las tablas cambia el resultado: sube la versión (ADR-0004 D11).

## Fuera de alcance
- 020: el cubo.

## Archivos
- src/Simulation/Water/BucketTables.cs
- tests/Simulation.Tests/Water/BucketTablesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: commit 8c894dab; no compilaba (CS0246, `BucketTables` no existe).
**Verde final**: `BucketTablesTests`, 8 de 8; `dotnet format --verify-no-changes` limpio.
**Decisión aplicada** `[PREGUNTA: aplicada la recomendada]`: para x ≥ 16, φ = 1/x y ψ = (x − 1)/x², porque ψ ≈ 1/x se aparta 0,004 de la curva, más que la cota 2⁻¹⁵. La entrada de la tabla es x en Q16.
**Revisión** (/revisar-codigo, propia): sin hallazgos. Sin `float`, sin `Math.Exp`, tablas derivadas en memoria con `DetMath`. No toca el estado, así que el hash de la partida no cambia.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: CHANGES REQUIRED · Archivos: BucketTables.cs, BucketTablesTests.cs

Automáticas: no repetidas en esta sesión; `comprobar-premisas.ps1` sin hallazgos y batería completa PASS (`production/informes/baterias/2026-12-16-bateria.md`). Implementación sin defectos encontrados; test (8c894dab) antes que implementación (7eaee4e8).

1. **Obligatorio.** El vector dorado no cubre la última entrada de ninguna de las dos tablas: en `tests/Simulation.Tests/Water/BucketTablesTests.cs:86-88`, `entry = 4096` da `x = 16 << 16`, que `src/Simulation/Water/BucketTables.cs:45` y `:54` resuelven con la asíntota sin leer `_phiQ16[4096]` ni `_psiQ16[4096]`. Esas dos entradas sí se usan al interpolar en (16 − 2⁻⁸, 16). Contradice el criterio «vector dorado del contenido de las dos tablas». — Consecuencia: esas entradas pueden cambiar (y con ellas el resultado) con el dorado en verde y sin subir la versión (ADR-0004 D11). — Propuesta: incluir en la suma una lectura que dependa de la entrada 4096 (por ejemplo `x = (16 << 16) - 1`) y regenerar `GoldenChecksum`; no arreglado aquí (sesión de solo revisión).
2. ADR DRIFT: ADR-0013 D5 y el primer criterio dicen «para x ≥ 16, φ ≈ ψ ≈ 1/x»; el código usa ψ = (x − 1)/x² (`BucketTables.cs:54`, decisión ya anotada en Evidencias). — Consecuencia: quien escriba la gemela de GPU siguiendo el texto del ADR obtendrá un ψ distinto, unos 0,004 en x = 16. — Propuesta: deuda (disparador: historia que implemente φ/ψ en el solver de GPU); proponer a la principal la nota en ADR-0013.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-007-detmath-exp-log.md
- Desbloquea: historia 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
