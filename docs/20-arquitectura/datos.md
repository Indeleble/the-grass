---
titulo: Arquitectura — datos, registro de contenido y ajustes
sistema: arquitectura
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/mods.md
  - docs/10-sistemas/revision-cruzada-2026-11-30b.md
  - docs/10-sistemas/partida/opciones-y-mods/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/00-vision/descripcion-del-juego.md
---

# Datos, registro de contenido y ajustes

Requisitos: TR-datos-001 a 007 y los esquemas de cada sistema (TR-recur-004, TR-alm-004, TR-edif-002, TR-rec-005, TR-min-005, TR-zonas-008, TR-cult-003, TR-proc-005, TR-suelo-004, TR-mapa-006, TR-camara-003, TR-luz-007). Decide ADR-0007 (Sonnet, tras el mini-spike SP-5). Regla vigente: `.claude/rules/data.md`.

## Lo que ya es premisa
- Todo valor de balance, parámetro de diseño y definición de contenido en `data/`, con esquema validado al arrancar e IDs de texto estables; el código define comportamientos (CLAUDE.md; paquete R-07, decisiones 1 y 2).
- Formato de texto con comentarios y esquema; no `.tres` (la simulación no puede depender de Godot). Unidad en el nombre (`_m`, `_s`, `_kg`). Versión de esquema por archivo y migraciones. Hash del conjunto de datos en el guardado y en la salida de SimCli.
- Los IDs de texto (ASCII, sin tildes: `lena`) se convierten a enteros al cargar; los bucles no buscan por texto.

## Registro de contenido
- Una tabla tipada por tipo de contenido (recursos, sustratos, especies, cultivos, tipos de edificio, almacenamiento, procesos, zonas, avisos, capas…), construida al arrancar y **inmutable durante la partida**.
- Capas de carga: juego base, después cada mod en el orden efectivo (F2 de opciones y mods). Para un mismo ID gana el último; cada entrada guarda su origen para el gestor («cambia contenido existente»). Operaciones: añadir, sustituir entera, parchear campos (TR-datos-006). Si el parche entra en el MVP o en el vertical slice lo decide ADR-0021; el registro lo admite desde el principio.
- El ID entero es el índice en la tabla de esta carga; en el guardado va el **ID de texto** (TR-guardado-003), y al cargar se vuelve a resolver.

## Validación al arrancar
1. Esquema de cada archivo (tipo, rango, unidad, campos obligatorios) con error «archivo, clave, motivo».
2. Referencias entre tablas (un cultivo que cita un recurso que no existe).
3. **Validaciones cruzadas entre sistemas, en un orden declarado** (TR-datos-003): cada validador declara qué tablas lee; se ejecutan en orden topológico, igual que los procesos (`determinismo.md` §2.2). Casos conocidos: horario de necesidades contra las franjas de tiempo; puestos de trabajo contra atributos practicables; F2 del ciclo de luz contra los datos de tiempo de la partida; tamaño mínimo de zona contra `m2_por_plaza`; latencia de tiempo (regla 11) contra las velocidades.
4. Datos base inválidos bloquean crear partida (inicio y fin, regla 4.1); un mod inválido queda «Con error» y no se activa (opciones y mods, regla 18).

## Convención de unidades y k (aviso N-A1, TR-datos-004)
Desde la opción C del tiempo observable, todo flujo de la actividad se escribe en cifras reales por día natural y la simulación lo multiplica por k. La revisión cruzada 30b encontró valores ya en «cuenta de mundo» (× k) junto a otros en natural en la misma tabla (`limite_lena_campamento_m3` = 24,4 frente a `lena_inicial_campamento_m3` = 1; `plantas_arranque_max`, `nopalera_plantas_min`).

Opciones:
- **(a, recomendada por la revisión)** Flujos y existencias iniciales en unidades naturales; capacidades y recuentos de mundo, ya en cuenta de mundo, con el sufijo `_mundo` en el nombre. El esquema marca cada campo con su clase (`natural` o `mundo`) y la carga solo aplica k a los `natural` que son flujos.
- (b) Todo en natural y k al crear la partida.

Requisito para el ADR, sea cual sea la opción: la clase de cada campo está en el esquema, no en el código; una prueba recorre los esquemas y falla si un campo de flujo no declara su clase. La decisión es del usuario (`vision-general.md`, decisión 4).

## Un parámetro, un dueño (aviso N-A3, TR-datos-005)
Cada parámetro vive en el archivo del sistema dueño; los demás lo citan por su clave (`necesidades.jornada_max_h`), nunca con una copia. Una prueba busca claves repetidas en `data/` y falla. El caso que lo motiva: `jornada_max_h` aparece en necesidades (dueño, rango 8–12) y en trabajo (10 h «provisional»); la corrección de la especificación de trabajo va por `/propagate-design-change`.

## Formato (SP-5 y ADR-0007)
| | TOML | JSON con esquema |
|---|---|---|
| Lectura humana y comentarios | Muy buena; comentarios nativos | Buena con JSONC (System.Text.Json admite comentarios con una opción) |
| Esquema y validación | Sin estándar; esquema propio o JSON Schema tras convertir | JSON Schema maduro, editores que autocompletan |
| Dependencias | Biblioteca externa (p. ej. Tomlyn) | Ninguna nueva (BCL) |
| Tablas largas (catálogos) | Algo verboso (`[[tabla]]`) | Natural |
| Para modders | Fácil de editar a mano | Fácil con editor; errores de comas |

Recomendada (inclinación, a confirmar con SP-5): JSON con comentarios y JSON Schema, por no añadir dependencias y por el soporte de editores; TOML si el usuario prima la edición a mano. Lo decide el usuario.

## Datos de presentación (TR-datos-007)
Asignación de acciones y contextos, capas y paletas, secciones del panel, curva del ciclo de luz, textos: mismo formato y mismo validador, cargados por `Presentation`/`Game`. Pueden leer datos de la simulación (franjas de tiempo) para validar, nunca al revés.

## Ajustes del jugador (TR-opciones-001, 002)
- Archivo por instalación en la carpeta de usuario de Godot (`user://`; ruta exacta en el ADR), con versión propia. No entra en la partida ni en el hash; nada cruza a `Simulation`.
- Valores por defecto en `data/` (opciones y mods, regla 5); opciones de mods registradas con ID estable; un valor de una opción retirada se ignora.
- Ilegible o de otra versión: valores por defecto, aviso llano y el archivo roto se conserva (caso 1).
- Carpeta de mods del jugador: también bajo `user://` (propuesta; la ruta es de ADR-0021).

## Preguntas abiertas
1. [PREGUNTA] Formato de `data/` (decisión 4 de `vision-general.md`).
2. [PREGUNTA] Convención `_mundo` (N-A1, decisión 4).
3. [PREGUNTA] Si el parche por campo entra en el MVP o con los mods del vertical slice.
