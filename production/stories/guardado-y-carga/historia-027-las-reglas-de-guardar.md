# Historia 027: Las reglas de guardar y sus textos

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (026 y permiso del usuario para la carpeta nueva `src/Presentation/Saves/`; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 5 a 8, 11, 17, 21 y 22; F1
**Pruebas**: `pruebas.md` de la misma carpeta: CA-04 a CA-08, CA-13, CA-19, CA-20, CA-23, CA-24 y CA-42, en su parte de decisión
**Requisitos**: TR-guardado-009
**ADR**: ADR-0011 (aprobado), ADR-0027 (aprobado) · **Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H027g-1: «Guardar» con guardado actual da «sustituir ese archivo»; sin él, o en una partida terminada cuyo guardado es anterior al final, da «pedir nombre».
- [ ] CA-H027g-2: el nombre propuesto sigue F1, con la semilla recortada y el sufijo entero, en inglés y en español. Un nombre vacío repone la propuesta.
- [ ] CA-H027g-3: un nombre igual al de otro guardado manual, sin contar mayúsculas ni espacios de los extremos, pide confirmar; el del guardado actual, no. Con dos iguales se sustituye el más reciente.
- [ ] CA-H027g-4: hay un guardado a la vez: una petición manual espera, otra posterior la reemplaza y una automática se salta.
- [ ] CA-H027g-5: dice si hay cambios sin guardar según la regla 17: cuentan los pasos y las órdenes, no la cámara, la pausa ni un guardado automático.
- [ ] CA-H027g-6: con el tiempo detenido no se puede guardar.
- [ ] CA-H027g-7: los textos del guardado (indicador, menú, diálogos, lista, motivos de fallo y de rechazo, incluidos los de TD-525) existen en inglés y español.

## Archivos
Contados sobre el código (2027-01-02), 4 de producción:
- src/Presentation/Saves/SaveFlow.cs (nuevo)
- src/Presentation/Saves/ProposedSaveName.cs (nuevo)
- data/locale/en/saves.po (nuevo)
- data/locale/es/saves.po (nuevo)

Tests: `tests/Presentation.Tests/Saves/SaveFlowTests.cs` y `ProposedSaveNameTests.cs` (nuevos).

## Notas de implementación
- `Presentation` no puede nombrar los tipos del guardado de `Simulation` (`Presentation_ReadsNoWorkingStateOfTheSimulation`): recibe nombre, tipo y fecha como datos propios.

## Dependencias
- Depende de: 026 y el permiso.
- Desbloquea: 030 y 036.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 030)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
