# Épica: Acequias que riegan
> **Capa**: Núcleo · **Estado**: Abierta (detrás de la 016 de obras hidráulicas) · **MVP**: sí (decisión del usuario, 2026-12-31), salvo AR9 y AR10 · **Historias**: 0 (sin escribir)
> **Especificaciones**: `agua/obras-hidraulicas` (reglas 1, 3, 4, 6 y 13; F1; caso 25), `interfaz/herramientas-de-trazado/extension.md` (reglas 32 y 33), `agua/hidrologia` (regla 15 y F2), `agua/riego` (regla 2), `mundo/terraformacion` (regla 11), `agricultura/cultivos` (regla 5); todas aprobadas · **Pruebas**: CA-62 a CA-68 de obras y CE-27 y CE-32 de la extensión
> Creada el 2026-12-31 (sesión r1232-aplicar-acequias). Informe: `production/informes/cambios-de-diseno/impacto-2026-12-31-acequias-que-riegan.md`.

## Visión general
Las acequias sirven para transportar e infiltrar agua. Aquí van la compuerta, el paso por los muros, la pared, la acequia de piedra y el dato de filtración de los muros. Va aparte de [obras-hidraulicas](obras-hidraulicas.md), que ya superó su límite de crecimiento.

Sin fichas todavía: `/create-stories` parte de estas filas y cuenta los archivos de cada una.

## Pendiente
«C1» a «C9» son las contradicciones del informe de impacto. C1 a C6 y C8 están resueltas en los documentos (decisión del usuario, 2026-12-31). Quedan abiertas C7 y C9: su fila no pasa a `Lista` hasta que el usuario las resuelva.

| Id | Pendiente | Decisión o fuente | Antes hace falta |
|---|---|---|---|
| AR1 | Compuerta a través de la acequia (recoge OH7 de obras-hidraulicas) | obras, regla 6 y F2; ADR-0020 D6 y nota S-7e | 016 de obras |
| AR2 | Compuerta de borde: estado, agua en CPU y en GPU, herramienta | obras, regla 6; extensión, regla 33, tabla de causas y CE-32; ADR-0020, nota del 2026-12-31 | AR1 |
| AR3 | La acequia atraviesa un muro, abierta o cubierta (recoge OH5 y OH6) | obras, regla 13; extensión, tabla de causas y CE-27; ADR-0020 D5 y notas del 2026-12-12 y del 2026-12-31 | — |
| AR4 | Muro levantado sobre una acequia. Hoy la validación no lo mira | obras, regla 3, casos 5 y 25 y CA-66; terraformación, regla 11 y CA-97; ADR-0008, nota del 2026-12-31 | AR3 |
| AR5 | Prueba con agua de la acequia con pared, también corriendo sobre un muro (`/spike`) | ADR-0020, notas del 2026-12-31 | — |
| AR6 | Pared: datos y F1; construir y guardar; agua en GPU; herramienta; dibujo (unas 5 historias) | obras, reglas 3, 4 y 13 y F1; extensión, reglas 28 y 32 | AR5; **C7 abierta** (qué celda de la cara lleva la pared y si una pasarela la cruza); **S1 abierta** (qué hace «a nivel» con pared: `production/informes/cambios-de-diseno/impacto-2026-12-31-sentido-del-agua.md`) |
| AR7 | Tipo de piedra: datos, material y aspecto | obras, reglas 1 y 4, `bed_infiltration_factor`, `bed_stone_m3_per_m2` (valor por fijar), CA-67 y CA-68; ADR-0013 y ADR-0020, notas del 2026-12-31 (id del tipo por fijar) | 033 de obras |
| AR8 | Dato de filtración de los muros, `seepage_mm_per_day`, a 0 | hidrología, regla 15; terraformación, Parámetros | — |
| AR9 | Después del MVP: formas y materiales realistas de la pared | obras, regla 3 | AR6 y diseño |
| AR10 | Después del MVP: surcos preparados a la vista (RF8 del informe de cambios). Pasa a la épica de cultivos cuando exista | cultivos, regla 5; riego, regla 2 | Diseño: cómo lleva el agua un surco de menos de 0,2 m; **C9 abierta** (la tercera tarea de cultivos no cuenta en su prioridad, su capacidad ni F7) |

## Prácticas que le tocan
- **Cableado pronto:** en su primer tercio, registro en la raíz, SimCli y soak corto con semilla fija.
- **Tests de cruce:** compuerta con muro, pared con esquina y muro con acequia.

## Definición de hecho de la épica
- Cada fila, con historia cerrada o movida a la épica de su sistema.
