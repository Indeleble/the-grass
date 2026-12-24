# Previa de `sesion/r741-fichas-terreno` (r742, solo lectura)

Primera pasada: `58600b56` (fichas 094 a 097). Repaso: `58600b56..bdde4126` (arreglos y partición de la 088e en 088e y 088e2). Segundo repaso: `bdde4126..5b94ce55` (M3 y m5). Contrastado con el código de `61e283c5`. Sin `dotnet` y sin ejecutar el juego.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Cerrados en el segundo repaso
- **M3 (medio):** la 088e añadía lógica de lotes que la herramienta no produce. Ahora recuerda solo `ResultValue`; `CanCancel` y `Cancel()` usan ese id; han salido el número de partes y la `[PREGUNTA]` de los ids consecutivos. El cruce usa un plano de dos trazos en un solo encargo, y «Qué hay hoy» dice que no se mandan lotes.
- **m5 (menor):** la 088e2 pone `CanCancel` directamente en el `ToolPanelState` desde `TerrainToolNode`, sin tocar `ActivePanelSource.cs`: siguen siendo 5 archivos.

## Cerrados en el repaso
- **M1:** CA-H096-2 pide el plano visible y con su clase con cualquier subherramienta; `TerrainPlanController.cs` es el tercer archivo y se nombran los dos tests que cambian. Viable: `Result` puede llegar sin que `HasEvaluatedPlan` sea cierto y el resumen del panel sigue vacío.
- **M2:** CA-H097-2 fija que `TrenchOverlay` recibe el texto y si debe verse, sin conocer `SizeText`, el selector ni la subherramienta.
- **m1:** CA-H095-1 ya no se contradice.
- **m2:** la 095 pide las lentas de `Content`, `Session` y `SimCli`.
- **m3:** tope de 350 líneas y extracción de `PieceCutter` en la 094 y la 095, con su recuento.
- **m4:** requisitos TR-trazado-007 y 008 añadidos donde tocaba.

## Comprobado de la 088e y la 088e2
- **Archivos:** 5 y 5. Los existentes existen; `TerrainToolSession.cs` ya no se cita. La 088e se puede probar entera sin Godot.
- **Reparto:** ningún criterio de la 088e original se pierde. El texto del rechazo queda en la 088e y los demás en la 088e2; el orden 088e → 088e2 es correcto.
- **Premisas:** la publicación da id e `IsUnfinished`, no el estado; `TakeSettled` filtra por id de herramienta, así que `terrain_cancel` no se cruza con `terrain`; `Frame` no se entera hoy de que un encargo termina, y el criterio lo pide.
- **Costes:** los ids citados son los del evaluador; `ToolPanel.cs:326-331` pinta el id de lo desconocido.
- **Deuda:** ninguna EXACTA; TD-519 solo por carpeta.

## Para la principal
- Épica: filas de 094 a 097 y 088e2, y el título nuevo de la 088e.
- Añadir «tras 097» a la 089b y la 088d.
- La 092 dice ir en serie con la 088e por `TerrainToolNode.cs`: ahora ese archivo es de la 088e2. La 096 también comparte `TerrainPlanController.cs` con 088e, 089b, 088d y 092: no van a la vez.
- Las 088e y 088e2 tocan `data/locale`: sus sesiones pasan también las lentas de `Content`, `Session` y `SimCli`.
- Las preguntas con recomendada aplicada (095, 096, 088e y 088e2) son del usuario; no cuentan como hallazgo.
