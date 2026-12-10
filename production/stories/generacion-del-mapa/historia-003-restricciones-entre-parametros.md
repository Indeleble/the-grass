# Historia 003: Restricciones entre parámetros del terreno

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-003-restricciones-entre-parametros
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), F4
**Pruebas**: `pruebas.md` de generación, CA-20 (parte geométrica)
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D14 (aprobado); ADR-0007 (aprobado)
**Resumen del ADR**: lo que los datos no permiten se rechaza al arrancar, nunca al generar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validación al arrancar con error que nombra restricción y parámetros.
- Prohibido: reintentos o errores al generar.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] CA-20 para V1–V10, V12–V14, V17–V20 y V25–V27: con igualdad se acepta (salvo V6 y V20) y por el mínimo representable se rechaza con la restricción y los valores.
- [ ] Los valores propuestos cumplen todas.

## Notas de implementación
- V1 a V20 usan los derivados `ancho_escarpe`, `escarpe_lecho`, `w_inicio` y `w_inicio_max` de F4.
- [PREGUNTA: aplicada la recomendada] V6, V7, V12, V19 y V26 usan parámetros de terraformación y caminos que aún no están en `data/`: se añaden aquí solo esos, en el archivo de su dueño, con el valor de su especificación.
- V11 está retirada; V22 es de clima.

## Fuera de alcance
- Historia 004: V15, V16, V21, V23, V24 y V28 (plantas).

## Archivos
- src/Content/MapGenerationRules.cs
- src/Content/MapGenerationBinding.cs
- data/world/terraforming/terraforming.jsonc
- data/logistics/roads/limits.jsonc
- tests/Simulation.Tests/Content/MapGenerationRulesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 001 y 002
- Desbloquea: historia 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
- Nota: si los archivos de esquema de los dos datos nuevos hacen pasar de 6 archivos, parar y consultar.
