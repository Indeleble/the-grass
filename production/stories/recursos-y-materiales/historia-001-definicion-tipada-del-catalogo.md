# Historia 001: Definición tipada de un recurso y unidades

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-recursos-001
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 1, 3, 4 y 5; F2
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-01, CA-02, CA-05 (parte de datos)
**Requisitos**: TR-recur-004
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0004 (D3, aprobado)
**Resumen del ADR**: el catálogo se convierte al cargar en tipos de `Simulation` con IDs de texto a entero; las cantidades son enteros en unidad mínima.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tipos de datos en `Simulation`; cantidades `long` en cm³, g, 0,1 L; `checked`.
- Prohibido: IDs enteros entre ejecuciones; valores de balance en el código.
- Límite: los bucles no buscan por texto.

## Criterios de aceptación
- [ ] CA-01: GIVEN un recurso con unidad «toneladas» WHEN se construye THEN se rechaza nombrando el recurso y el campo.
- [ ] CA-02: masa por unidad 0 o −1 se rechaza; 0,001 se acepta; un recurso en kg con masa 2 se rechaza y con 1 se acepta.
- [ ] CA-REC001-3: unidades admitidas: los textos `m3`, `kg`, `l`, `pieza`; `M3`, `m³`, ` kg `, vacío o `fanega` se rechazan con `FormatException` `[PREGUNTA: aplicada la recomendada: textos y tipo de excepción]`; `default` de la unidad no es válido.
- [ ] CA-05 (datos): una cantidad de 2,5 de un recurso en piezas se rechaza al convertir.
- [ ] CA-REC001-5: masa de una cantidad (F2) exacta en gramos, sin pérdida de resto no declarada.
- [ ] Determinismo: la asignación de enteros depende solo del conjunto de IDs.
- [ ] Rendimiento: sin impacto por paso.

## Notas de implementación
- Reutiliza `ContentTable` y los tipos de cantidad de la épica de números. La lectura de JSONC es la historia 002.
- Los tipos de cantidad (`Mass`, `Volume`, `WaterVolume`, `Ratio`) viven en `TheGrass.ModApi` (manifiesto 2026-12-03d).

## Fuera de alcance
- Historia 002: esquema y validaciones cruzadas. 003: `data/`.

## Archivos
- src/Simulation/Resources/ResourceDefinition.cs
- src/Simulation/Resources/ResourceUnit.cs
- src/Simulation/Resources/ResourceAttribute.cs
- src/Simulation/Resources/ResourceMass.cs
- tests/Simulation.Tests/Recursos/ResourceDefinitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Recursos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Recursos" --logger "console;verbosity=minimal"`, con solo las firmas:
```
Create_UnknownUnit_IsRejectedNamingTheResourceAndTheField [FAIL]
   Expected: typeof(System.FormatException)  Actual: typeof(System.NotImplementedException)
MassOf_FractionOfAGram_IsDeclaredAsRemainder [FAIL]
   System.NotImplementedException : The method or operation is not implemented. (ResourceDefinition.Create)
Con error! - Con error: 44, Superado: 0, Omitido: 0, Total: 44
```
Los 44 casos de `ResourceDefinitionTests` fallan por `NotImplementedException` en las firmas vacías.

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md; production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md
- Condición previa cumplida: permiso del usuario concedido (2026-12-05) para crear `src/Simulation/Resources/` y `tests/Simulation.Tests/Recursos/`.
- Desbloquea: historias 002 y 005

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
