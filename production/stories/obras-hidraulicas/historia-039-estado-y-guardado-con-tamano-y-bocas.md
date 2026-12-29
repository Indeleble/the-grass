# Historia 039: La acequia guarda su ancho, su hondo y sus bocas

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2
> **Estado**: Bloqueada (035; revisión de criterios por `qa-tester`)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1137: creada)

## Contexto
**Origen**: con tamaño libre, el tipo ya no dice cuánto mide una acequia: tiene que recordarlo ella. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §6.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2 y 3.
**Pruebas**: CA-56 (el estado que la hace posible) y las de guardado de la 004.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D2 y nota del 2026-12-29; ADR-0012 (aprobado), guardado.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código)
- `Ditch` (`IDitchReader.cs`) lleva trazo, tipo, pendiente y soleras fijadas (`Pins`, siempre vacías). `Ditches.Saving.cs` va por la versión 1.
- Ninguna partida real tiene acequias: no hay herramienta.

## Criterios de aceptación
- [ ] `Ditch` lleva además ancho (cm), hondo (0,1 mm), si el arranque es boca y si el final es boca. Test antes (aserción que falla: el hash de dos acequias que solo se diferencian en el ancho es el mismo). Lo mismo con el hondo y con cada boca.
- [ ] Guardar y cargar devuelve los cuatro valores y las soleras fijadas; el hash antes y después es igual.
- [ ] La sección pasa a versión 2. La versión 1 se lee **solo si está vacía**; con acequias se rechaza como guardado ilegible, con su mensaje `[PREGUNTA: aplicada la recomendada: no hay partidas que migrar]`.
- [ ] Al cargar se rechaza como corrupto un ancho o un hondo ≤ 0. No se comprueban contra los rangos de los datos: un mod puede haberlos cambiado después.
- [ ] `BuildDitchHandler` escribe el ancho y el hondo por defecto del tipo y ninguna boca, hasta la 040. La acequia construida es la misma que hoy, cara a cara.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/HydraulicWorks/IDitchReader.cs
- src/Simulation/HydraulicWorks/Ditches.cs
- src/Simulation/HydraulicWorks/Ditches.Saving.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchesTests.cs`, `Session/SessionDitchesTests.cs`.

## Fuera de alcance
- Que el comando los reciba ([040](historia-040-construir-acequia-con-tamano-y-toma.md)). Publicar el hondo a la vista ([043](historia-043-campo-de-la-acequia-con-eje-y-ancho.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
El hash con acequias. Sin ellas, el del estado no debe cambiar: se comprueba el punto del día 1 a las 12:00.

## Dependencias
- Depende de: 035.
- Desbloquea: 040 y 043.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
