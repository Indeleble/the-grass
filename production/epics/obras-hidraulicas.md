# Épica: Obras hidráulicas
> **Capa**: Núcleo `[PREGUNTA: aplicada la recomendada: Núcleo, como hidrología, porque D1–D6 de ADR-0020 cambian el solver del agua]` · **Estado**: Aplazada · **Historias**: 0 (sin escribir; la auditoría estima unas 8)
> **Especificación**: `docs/10-sistemas/agua/obras-hidraulicas/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema (aprobado) · **Módulo**: Agua (`TheGrass.Simulation.Water`; adaptador `TheGrass.WaterGpu`)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-20 (sesión r437, permiso del usuario del 2026-12-20) por el hueco H5 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`: hidrología dice «Fuera de esta épica: canales de cara, conductos y compuertas (ADR-0020, D1–D6; obras hidráulicas)» y esa épica no existía.

## Visión general
Acequias, conductos bajo muro y compuertas dentro del solver del agua: los campos por cara de la rejilla, la acequia como entidad con su trazo, el formato en la GPU y en la gemela, el planificador de subpasos con canales, el conducto C3KF y la compuerta de fondo. Lo que ya existe no se repite: el contrato de extracciones y el reparto a igual fracción (ADR-0020 D7 y D8) están en hidrología, y la función pura que pasa del trazo a las caras está hecha (geometría compartida 014).

Sin historias todavía. Esta épica solo recoge lo que la alimenta para que `/create-stories` lo encuentre.

## Decisiones que la gobiernan
- **ADR-0020** (aprobado el 2026-12-03, D1–D6) y sus notas posteriores: S-7d (TFx, 2026-12-03), S-7e (compuerta de fondo GR, 2026-12-03), compuerta en una cara de conducto (2026-12-03), S-7f y S-7g (estabilidad, 2026-12-04) y activación de trozos con conductos (2026-12-12).
- **ADR-0001** (nota del 2026-12-04: `factor_cfl_2d` 0,8 y `theta_difusion` 0,9) para la estabilidad del depósito; su implementación es de hidrología.
- **TR-ohid-003** (respuesta de la compuerta al agua), `resuelto` por ADR-0020 D6 con la nota de S-7e.

## Lo que ya existe fuera de esta épica
| Qué | Dónde | Estado |
|---|---|---|
| Del trazo a las caras (reparto `T/n`, ida y vuelta, lista de caras) | [geometría compartida 014](../stories/geometria-compartida/historia-014-acequias-caras-y-uniones.md) | Hecha (desbloqueada por S-7d el 2026-12-03; la auditoría la daba por bloqueada) |
| Contrato de extracciones BT y reparto (ADR-0020 D7, D8) | [hidrología](hidrologia.md) 006, 024a, 024 | Hechas |

## Pendiente
Una fila por decisión, condición o spike que alimenta la épica. Ninguna ficha de S-7 a S-7g tiene todavía `## Destino` (`.claude/rules/spikes.md`); cuando la tengan, sus filas apuntarán a esta épica con «epica aplazada: obras-hidraulicas».

| Id | Pendiente | Decisión o fuente (ruta:ancla) | Spike (Destino) | Disparador |
|---|---|---|---|---|
| OH1 | Campos por cara: `channelLength`, `opening`, marca `conduit`; la fila existe mientras hay canal; `ChannelEdits` con los seis campos; la tabla de caras es estado (hash y guardado) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D1 | S-7 `spike-esquina-canales` y S-7c `spike-acequias-libres` (sin `## Destino`) | Primera historia de la épica |
| OH2 | La acequia como entidad: trazo canónico, tipo, pendiente, soleras fijadas y estado de obra; cadena de caras derivada y comprobada al cargar; el comando lleva trazo y lista de caras y el manejador la comprueba | ADR-0020 D2 | S-7c `spike-acequias-libres` (sin `## Destino`) | Tras OH1 |
| OH3 | Formato TF en la GPU con la mejora TFx (bit «extendida») y la misma marca por trozo en la gemela; presupuesto ≤ 5 % (0 y 200 acequias) y ≤ 10 % (2.000). La medida sin acequias se repite en la historia (TFx quedó 0,6 puntos sobre TF) | ADR-0020 D3 y nota «S-7d, núcleo TFx» | S-7b `spike-coste-canales` y S-7d `spike-nucleo-canales` (sin `## Destino`) | Tras OH1 |
| OH4 | Planificador SCp: `maxChannelDepth` en el resumen y N = máx(N₁, N₂) con la cara de canal más corta | ADR-0020 D4 | S-7b `spike-coste-canales` (sin `## Destino`) | Tras OH1 |
| OH5 | Conducto bajo muro C3KF: enlace de A a B, techo, pérdida y salida libre; solo cruce recto de un muro de una celda; demoler el muro deja canal abierto; `conduit_local_loss` (ADR-0020: `perdida_local_conducto`) = 1,5 (1,0–2,8) y `conduit_height_m` (ADR-0020: `altura_conducto_m`) = 0,5 (0,2–1) en la carpeta de OH8; nombres en inglés propuestos, pendientes del glosario | ADR-0020 D5 | S-7 `spike-esquina-canales` (sin `## Destino`) | Tras OH1 y OH4 |
| OH6 | Condición del solver con conductos: validar al montar `periodo de activación × salto máximo ≤ lado del trozo` (salto 2) y añadir la sonda P1 con un conducto en el borde de un trozo | `production/epics/hidrologia.md:135-136`; ADR-0020 nota del 2026-12-12 (H2 de la revisión adversaria del agua) | — (revisión `codigo-agua-adversaria-2026-12-12.md`) | La historia que traiga conductos (OH5) |
| OH7 | Compuerta de fondo GR: la apertura limita la lámina a `opening × ditch_depth_m` (ADR-0020: `apertura × profundidad_acequia_m`), `gate_loss` (ADR-0020: `perdida_compuerta`; nombre en inglés propuesto, pendiente del glosario) = 2,7 (2,0–4,0), solo si la hoja toca el agua; cerrada pone el caudal a 0; `half_opening_fraction` (ADR-0020: `apertura_media`) 0,5 deja pasar el 82–90 %; en una cara de conducto solo abierta o cerrada (TR-ohid-003) | ADR-0020 D6 y notas «S-7e» y «compuerta en una cara de conducto»; `epics/indice.md:65` («las compuertas no tienen historia todavía») | S-7e `spike-compuerta`; estabilidad S-7f `spike-estabilidad-agua` y S-7g `spike-remedio-agua` (sin `## Destino`) | Tras OH1; la estabilidad (ADR-0001, nota del 2026-12-04) hecha en hidrología |
| OH8 | Datos por tipo de acequia en una carpeta nueva bajo `data/water/` (donde ya viven `core` e `hydrology`), nombre propuesto `data/water/hydraulic_works/` (no se crea aún): `min_ditch_curve_radius_m` (ADR-0020: `radio_curva_min_acequia_m`; ya en el glosario) = 2, rango 2–50 (CA-40), más los de OH5 y OH7. Carpeta, archivos y claves en inglés (CLAUDE.md, «Idioma»; ADR-0026). La carpeta nueva se pregunta al usuario | ADR-0020 D2 y D10; obras hidráulicas «Parámetros» | S-7c `spike-acequias-libres` (sin `## Destino`) | Primera historia de la épica |
| OH9 | Acequia con soleras fijadas en puntos intermedios: **un solo trazo** (decisión del usuario, 2026-12-03, pregunta 8 de ADR-0020). La ficha `spike-acequias-libres.md:215` sigue marcándola `[PREGUNTA]` sin actualizar | ADR-0020 D2 «Un trazo se reparte entero» y «Preguntas abiertas» 8 | S-7c `spike-acequias-libres` (sin `## Destino`) | Decidido; entra en OH2 |
| OH10 | Interpretaciones técnicas no aisladas en S-7: reparto contra el agua del inicio del paso (D7) y zanja con ancho nominal con la compuerta cerrada (D1). Se fijan con el primer test de la gemela | ADR-0020 «Preguntas abiertas», pendiente técnico | S-7 `spike-esquina-canales` (sin `## Destino`) | Primera historia de la épica |
| OH11 | Uniones de dos acequias con agua (celda con 3 o más caras) y acequia que nace de otra: sin medir con agua | ADR-0020 D1 («sin medir con agua»); `spike-acequias-libres.md`, «Pendiente» 2 | S-7c `spike-acequias-libres` (sin `## Destino`) | Historia de uniones de acequias, con medida |

## Disparador que la reactiva
`[PREGUNTA: aplicada la recomendada: después del primer hito visible (D129, agua y tiempo) y con la gemela de hidrología cerrada; antes de lanzarla, la principal decide con el usuario]` Antes de la primera historia: `## Destino` en las fichas de S-7 a S-7g que apunte a estas filas, y la historia de cableado mínimo (registro en la raíz, SimCli y soak corto; práctica 4 de épica).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Capa de la épica: Núcleo.
- `[PREGUNTA: aplicada la recomendada]` Disparador: tras el hito D129 y la gemela de hidrología.
- `[PREGUNTA]` Carpeta nueva bajo `data/water/`, propuesta `data/water/hydraulic_works/` (OH8): se pregunta al usuario al escribir la historia (CLAUDE.md, «Roles»).
- `[PREGUNTA]` Nombres en inglés propuestos `conduit_local_loss`, `conduit_height_m` y `gate_loss` (OH5, OH7): los fija la principal en el glosario de identificadores antes de la primera historia.
