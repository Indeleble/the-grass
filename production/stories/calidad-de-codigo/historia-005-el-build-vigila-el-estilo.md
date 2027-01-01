# Historia 005: El build para de verdad las faltas de estilo

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (codigo, sección 4)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos (configuración)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: las reglas `opción = valor:warning` de `.editorconfig:18-22` las ve el editor, pero no el build con el SDK 8, según la documentación de Microsoft. `CodeMetricsConfig.txt:1` dice que el límite 10 no está confirmado, y lo está desde el 2026-12-05 (`.claude/rules/codigo.md`).
**Qué hace**: pone la gravedad de forma que el build la respete y corrige el comentario.
**Especificación**: N/A (calidad interna) · **ADR**: N/A · **Ensamblado**: todos · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H005-1: `.editorconfig` lleva `dotnet_diagnostic.IDE0011`, `IDE0161` e `IDE0065` con `severity = warning`.
- [ ] CA-H005-2: comprobado compilando: un `if` sin llaves, un `namespace` con llaves y un `using` dentro del `namespace` paran el build, cada uno por separado. Las pruebas se retiran; la ficha copia los tres errores.
- [ ] CA-H005-3: la solución compila sin avisos. Si IDE0065 saca incumplimientos, se arreglan en un commit `refactor` aparte; si son más de 5 archivos, IDE0065 se queda fuera y se dice.
- [ ] CA-H005-4: `CodeMetricsConfig.txt` ya no dice PROVISIONAL y cita la fecha en que se confirmó.

## Archivos
Contados sobre el código (2027-01-01), 2 de configuración:
- .editorconfig
- CodeMetricsConfig.txt

## Fuera de alcance
IDE0005 (ya lo mira un script) e IDE0130 (carpeta y `namespace` iguales): se valora cuando la 030 cierre el caso de `GameStatus/`.

## Dependencias
Ninguna.

## Evidencias
**Exigido**: salida del build con cada falta.
**Fallo inicial**: N/A (configuración; los tres errores de CA-H005-2 hacen de prueba)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Configuración: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
