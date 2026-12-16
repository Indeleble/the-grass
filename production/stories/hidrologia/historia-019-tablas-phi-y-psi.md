# Historia 019: Tablas φ y ψ del cubo exponencial

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-019-tablas-phi-psi
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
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
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: BucketTables.cs, BucketTablesTests.cs

Segunda pasada, sobre el arreglo (sesión r208), con `comprobar-premisas.ps1` sin hallazgos. Sustituye el CHANGES REQUIRED de la revisión retroactiva del mismo día.

1. El vector dorado no leía la última entrada de φ ni de ψ (en x = 16 la lectura pública usa la asíntota). — Consecuencia: esas entradas podían cambiar, y con ellas el resultado, con el dorado en verde y sin subir la versión (ADR-0004 D11). — Arreglado en 03c6f9ad (test antes, 9bca4672: 2 casos en rojo, `Assert.NotEqual() Failure: Values are equal`; después 10 de 10). La suma lee los dos arrays enteros. `GoldenChecksum` no cambia: en Q16 las dos entradas coinciden con la asíntota. No se toca `src/`.
2. ADR DRIFT: ADR-0013 D5 y el primer criterio dicen «para x ≥ 16, φ ≈ ψ ≈ 1/x»; el código usa ψ = (x − 1)/x² (`BucketTables.cs:54`, decisión ya anotada en Evidencias). — Consecuencia: quien escriba la gemela de GPU siguiendo el texto del ADR obtendrá un ψ distinto, unos 0,004 en x = 16. — Propuesta: deuda (disparador: historia que implemente φ/ψ en el solver de GPU); proponer a la principal la nota en ADR-0013.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-007-detmath-exp-log.md
- Desbloquea: historia 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: defecto de la revision arreglado por r208 con su test antes; decisiones aceptadas en bloque por el usuario el 2026-12-16; nota pendiente sobre psi en ADR-0013 D5
