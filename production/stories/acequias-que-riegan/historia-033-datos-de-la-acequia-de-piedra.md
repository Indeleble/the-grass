# Historia 033: La acequia de piedra: datos

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR7
> **Estado**: Bloqueada (decisión: piedra por m²)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: el segundo tipo de acequia: pierde menos agua y cuesta piedra.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 1 y 4 y Parámetros.
**Pruebas**: CA-68 (los datos) y CA-67 (el factor).
**Requisitos**: TR-ohid-001, TR-agua-017.
**ADR**: ADR-0013 y ADR-0020 (notas del 2026-12-31); aprobados.
**Ensamblados**: Simulation, Content · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Hay un solo tipo, `earth`. Los tamaños y límites del de piedra son los mismos.
- `bed_stone_m3_per_m2` está «por fijar en la historia de datos».

## Criterios de aceptación
- [ ] Se cargan dos tipos, `earth` y `stone`; `earth` con factor 1 y piedra 0, y `stone` con factor 0,2 y la cantidad que fije el usuario.
- [ ] `bed_infiltration_factor` fuera de 0–1, o `bed_stone_m3_per_m2` negativo: la carga se detiene y el mensaje nombra tipo y parámetro.
- [ ] Una acequia existente sigue siendo de tierra.

## Archivos
Producción: 4 (≤ 5).
- `data/water/hydraulic_works/ditch_types.jsonc`
- `data/water/hydraulic_works/ditch_types.schema.json`
- `src/Content/DitchTypeBinding.cs`
- `src/Simulation/HydraulicWorks/DitchType.cs`
Tests: los de contenido de `ditch_types` (casos nuevos).

## Fuera de alcance
- Usar el factor: [034](historia-034-la-acequia-de-piedra-pierde-menos.md). Elegir el tipo: [035](historia-035-elegir-y-ver-la-acequia-de-piedra.md).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: id stone]`.
- Piedra por m²: propuesta 0,15 (un revestimiento de unos 15 cm), sin fuente todavía.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Cambia el hash del contenido.

## Dependencias
- **Depende de**: la decisión del usuario.
- **Desbloquea**: 034 y 035.
- **En serie con**: 019 y 028 (mismos archivos).

## Evidencias
- **Tipo**: Datos · **Exigido**: tests de carga en verde.
- **Fallo inicial**: no se exige (Datos o Visual); si hay lógica, su aserción.
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
